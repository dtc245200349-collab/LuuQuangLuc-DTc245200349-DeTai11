using Npgsql;
using System.Net.Mail;
using System.Data;
using Microsoft.AspNetCore.SignalR;
using Notify;
using Grpc.Core;

var b = WebApplication.CreateBuilder(args);
var db = NpgsqlDataSource.Create(b.Configuration["DB"] ?? throw new Exception("Missing DB"));
b.Services.AddSingleton(db);
b.Services.AddHostedService<Dispatcher>();
b.Services.AddSignalR();
b.Services.AddGrpcClient<Policy.PolicyClient>(o => o.Address = new Uri(b.Configuration["POLICY"]!));

var app = b.Build();
await using (var init = db.CreateCommand("""
    CREATE TABLE IF NOT EXISTS campaigns(
        id uuid PRIMARY KEY, name text, subject text, body text, started bool DEFAULT false);
    CREATE TABLE IF NOT EXISTS deliveries(
        id uuid PRIMARY KEY, campaign uuid REFERENCES campaigns, email text,
        status text DEFAULT 'Pending', attempts int DEFAULT 0, worker text, error text,
        queued timestamptz, UNIQUE(campaign,email));
    CREATE OR REPLACE VIEW summary AS
        SELECT c.id, c.name, c.started, count(*)::int total,
        count(*) FILTER(WHERE status='Pending')::int pending,
        count(*) FILTER(WHERE status='Sent')::int sent,
        count(*) FILTER(WHERE status='Failed')::int failed
        FROM campaigns c JOIN deliveries d ON c.id=d.campaign GROUP BY c.id;
    """))
    await init.ExecuteNonQueryAsync();

app.MapPost("/campaigns", async Task<IResult> (Draft input, Policy.PolicyClient policy) =>
{
    var emails = (input.Recipients ?? []).Select(x => x?.Trim().ToLowerInvariant() ?? "").Distinct().ToArray();
    if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Subject)
        || string.IsNullOrWhiteSpace(input.Body) || emails.Length is < 1 or > 5000
        || input.Subject.IndexOfAny(['\r','\n']) >= 0
        || emails.Any(x => !MailAddress.TryCreate(x, out var a) || a.Address != x))
        return Results.BadRequest("Kiểm tra nội dung và danh sách 1–5000 địa chỉ.");
    try
    {
        var check = await policy.CheckAsync(new Content { Subject = input.Subject, Body = input.Body },
            deadline: DateTime.UtcNow.AddSeconds(3));
        if (!check.Allowed) return Results.BadRequest(check.Reason);
    }
    catch (RpcException) { return Results.Problem("Dịch vụ kiểm tra chưa sẵn sàng", statusCode: 503); }

    var id = Guid.NewGuid();
    await using var conn = await db.OpenConnectionAsync();
    await using var tx = await conn.BeginTransactionAsync();
    await using var cmd = new NpgsqlCommand("""
        INSERT INTO campaigns(id,name,subject,body) VALUES(@id,@name,@subject,@body);
        INSERT INTO deliveries(id,campaign,email) SELECT gen_random_uuid(),@id,unnest(@emails);
        """,conn,tx);
    cmd.Parameters.AddWithValue("id",id);
    cmd.Parameters.AddWithValue("name",input.Name);
    cmd.Parameters.AddWithValue("subject",input.Subject);
    cmd.Parameters.AddWithValue("body",input.Body);
    cmd.Parameters.AddWithValue("emails",emails);
    await cmd.ExecuteNonQueryAsync();
    await tx.CommitAsync();
    return Results.Created($"/campaigns/{id}",new { id, total = emails.Length });
});
app.MapGet("/campaigns", () => Store.List(db));
app.MapGet("/campaigns/{id:guid}", async (Guid id) =>
    (await Store.List(db,id)).FirstOrDefault() is {} item ? Results.Ok(item) : Results.NotFound());
app.MapGet("/campaigns/{id:guid}/deliveries", async (Guid id) =>
{
    await using var cmd = db.CreateCommand("""
        SELECT json_agg(t) FROM (SELECT id,email,status,attempts,worker,error FROM deliveries
        WHERE campaign=@id ORDER BY email) t
        """);
    cmd.Parameters.AddWithValue("id",id);
    return await cmd.ExecuteScalarAsync() is string json ? Results.Text(json,"application/json") : Results.NotFound();
});
app.MapPost("/campaigns/{id:guid}/start", (Guid id) => Store.Change(db,id,false));
app.MapPost("/campaigns/{id:guid}/retry-failed", (Guid id) => Store.Change(db,id,true));
app.MapHub<ProgressHub>("/progress");
app.MapPost("/graphql", GraphEndpoint.Run);

app.Run();

record Draft(string Name, string Subject, string Body, string[] Recipients);
record Summary(Guid Id, string Name, bool Started, int Total, int Pending, int Sent, int Failed);

static class Store
{
    public static async Task<List<Summary>> List(NpgsqlDataSource db, Guid? id = null)
    {
        await using var cmd = db.CreateCommand("SELECT * FROM summary" + (id.HasValue ? " WHERE id=@id" : ""));
        if (id.HasValue) cmd.Parameters.AddWithValue("id",id.Value);
        await using var r = await cmd.ExecuteReaderAsync();
        List<Summary> rows = [];
        while (await r.ReadAsync())
            rows.Add(new(r.GetGuid(0),r.GetString(1),r.GetBoolean(2),r.GetInt32(3),r.GetInt32(4),r.GetInt32(5),r.GetInt32(6)));
        return rows;
    }

    public static async Task<IResult> Change(NpgsqlDataSource db, Guid id, bool retry)
    {
        await using var cmd = db.CreateCommand(retry
            ? "UPDATE deliveries SET status='Pending',queued=NULL,error=NULL WHERE campaign=@id AND status='Failed'"
            : "UPDATE campaigns SET started=true WHERE id=@id AND NOT started");
        cmd.Parameters.AddWithValue("id",id);
        if (await cmd.ExecuteNonQueryAsync() > 0) return Results.Accepted($"/campaigns/{id}",new { id });
        return (await List(db,id)).Count == 0 ? Results.NotFound() : Results.Conflict();
    }
}

class ProgressHub : Hub
{
    public Task Watch(Guid id) => Groups.AddToGroupAsync(Context.ConnectionId,id.ToString());
}
