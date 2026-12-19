using Npgsql;

class Dispatcher(NpgsqlDataSource db) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {

        while (!stop.IsCancellationRequested)
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    // Mô phỏng lỗi lần đầu để kiểm tra chức năng chạy lại.
                    await using var cmd = db.CreateCommand("""
                        UPDATE deliveries SET attempts=attempts+1, worker='Simulator',
                        status=CASE WHEN email LIKE 'retry+%' AND attempts=0 THEN 'Failed' ELSE 'Sent' END,
                        error=CASE WHEN email LIKE 'retry+%' AND attempts=0 THEN 'Demo failure' END
                        WHERE id=(SELECT d.id FROM deliveries d JOIN campaigns c ON d.campaign=c.id
                            WHERE c.started AND d.status='Pending' LIMIT 1 FOR UPDATE OF d SKIP LOCKED)
                        """);
                    await cmd.ExecuteNonQueryAsync(stop);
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
