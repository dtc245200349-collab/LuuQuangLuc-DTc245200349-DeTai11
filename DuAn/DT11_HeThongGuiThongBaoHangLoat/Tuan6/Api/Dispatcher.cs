using Npgsql;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using System.Text;

class Dispatcher(NpgsqlDataSource db, IHubContext<ProgressHub> hub) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        var last = new Dictionary<Guid,Summary>();

        while (!stop.IsCancellationRequested)
        {
            try
            {
                var factory = new ConnectionFactory {
                    HostName = Environment.GetEnvironmentVariable("BROKER") ?? "broker",
                    UserName = "student", Password = "local_lab", AutomaticRecoveryEnabled = false
                };
                await using var conn = await factory.CreateConnectionAsync(stop);
                await using var channel = await conn.CreateChannelAsync(new CreateChannelOptions(true,true));
                await channel.QueueDeclareAsync("notify.jobs", durable:true, exclusive:false, autoDelete:false);
                while (!stop.IsCancellationRequested)
                {
                    await using var next = db.CreateCommand("""
                        SELECT d.id FROM deliveries d JOIN campaigns c ON d.campaign=c.id
                        WHERE c.started AND d.status='Pending' AND
                        (queued IS NULL OR queued < now()-interval '2 minutes') LIMIT 50
                        """);
                    var jobs = new List<Guid>();
                    await using (var reader = await next.ExecuteReaderAsync(stop))
                        while (await reader.ReadAsync(stop)) jobs.Add(reader.GetGuid(0));
                    foreach (var id in jobs)
                    {
                        var props = new BasicProperties { Persistent=true, MessageId=id.ToString() };
                        await channel.BasicPublishAsync("", "notify.jobs", true, props, id.ToByteArray(), stop);
                        await using var mark = db.CreateCommand("UPDATE deliveries SET queued=now() WHERE id=@id AND status='Pending'");
                        mark.Parameters.AddWithValue("id",id);
                        await mark.ExecuteNonQueryAsync(stop);
                    }
                    foreach (var row in await Store.List(db))
                    {
                        if (last.GetValueOrDefault(row.Id) == row) continue;
                        await hub.Clients.Group(row.Id.ToString()).SendAsync("Progress",row,stop);
                        last[row.Id] = row;
                    }
                    await Task.Delay(400,stop);
                }
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                Console.Error.WriteLine(ex.Message);
                await Task.Delay(2000,stop);
            }
        }
    }
}
