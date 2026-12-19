using RabbitMQ.Client;
using System.Text;
using RabbitMQ.Client.Events;
using Npgsql;
using System.Net.Mail;

using var shutdown = new CancellationTokenSource();
var stop = shutdown.Token;
await using var db = NpgsqlDataSource.Create(Environment.GetEnvironmentVariable("DB")!);
var factory = new ConnectionFactory {
    HostName = Environment.GetEnvironmentVariable("BROKER") ?? "broker",
    UserName = "student", Password = "local_lab", AutomaticRecoveryEnabled = false
};
await using var conn = await factory.CreateConnectionAsync(stop);
await using var channel = await conn.CreateChannelAsync();
await channel.QueueDeclareAsync("notify.jobs", durable:true, exclusive:false, autoDelete:false);
await channel.BasicQosAsync(0, prefetchCount:1, global:false);
var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_,e) =>
{
    if (e.Body.Length != 16)
    {
        await channel.BasicNackAsync(e.DeliveryTag,false,requeue:false);
        return;
    }
    var id = new Guid(e.Body.Span);
    try
    {
        await Deliver(id);
        await channel.BasicAckAsync(e.DeliveryTag,multiple:false);
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        await Task.Delay(1000);
        if (channel.IsOpen) await channel.BasicNackAsync(e.DeliveryTag,false,requeue:true);
    }
};
await channel.BasicConsumeAsync("notify.jobs",autoAck:false,consumer:consumer);
while (channel.IsOpen) await Task.Delay(500);
return 1;

async Task Deliver(Guid id)
{
    await using var sql = await db.OpenConnectionAsync();
    await using var tx = await sql.BeginTransactionAsync();
    await using var get = new NpgsqlCommand("""
        SELECT d.email,c.subject,c.body,d.attempts FROM deliveries d JOIN campaigns c ON d.campaign=c.id
        WHERE d.id=@id AND d.status='Pending' AND c.started FOR UPDATE OF d
        """,sql,tx);
    get.Parameters.AddWithValue("id",id);
    await using var r = await get.ExecuteReaderAsync();
    if (!await r.ReadAsync()) return;
    string email=r.GetString(0), subject=r.GetString(1), body=r.GetString(2);
    int attempt=r.GetInt32(3)+1;
    await r.CloseAsync();
    string error="";
    try
    {
        if (email.StartsWith("retry+") && attempt==1) throw new SmtpException("Demo failure");
        using var smtp = new SmtpClient(Environment.GetEnvironmentVariable("SMTP")!,1025);
        using var message = new MailMessage("notify@example.test",email,subject,body);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await smtp.SendMailAsync(message,timeout.Token);
    }
    catch (Exception ex) when (ex is SmtpException or OperationCanceledException or FormatException)
    {
        error=ex.Message;
    }
    var status=error=="" ? "Sent" : "Failed";
    await using var save = new NpgsqlCommand("""
        UPDATE deliveries SET status=@status,attempts=@attempt,worker=@worker,error=NULLIF(@error,'') WHERE id=@id
        """,sql,tx);
    save.Parameters.AddWithValue("id",id);
    save.Parameters.AddWithValue("status",status);
    save.Parameters.AddWithValue("worker",Environment.MachineName);
    save.Parameters.AddWithValue("attempt",attempt);
    save.Parameters.AddWithValue("error",error);
    await save.ExecuteNonQueryAsync();
    await tx.CommitAsync();
    Console.WriteLine($"{Environment.MachineName} {id} {status} attempt={attempt}");
}
