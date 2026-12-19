using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;

using var http = new HttpClient { BaseAddress = new Uri(args.FirstOrDefault() ?? "http://localhost:18106") };
var draft = new { name="Lịch thi", subject="Lịch thi học kỳ", body="Phòng 301, 8 giờ thứ Hai.",
    recipients=new[] { "an@example.test","binh@example.test","AN@example.test","retry+chi@example.test" } };

var created = await http.PostAsJsonAsync("/campaigns",draft);
Console.WriteLine($"POST {created.StatusCode}");
created.EnsureSuccessStatusCode();
var data = await created.Content.ReadFromJsonAsync<JsonElement>();
var id = data.GetProperty("id").GetGuid();
var path = $"/campaigns/{id}";
Console.WriteLine(path);
await using var connection = new HubConnectionBuilder().WithUrl(new Uri(http.BaseAddress,"/progress")).Build();
connection.On<JsonElement>("Progress",x => Console.WriteLine($"SignalR {x}"));
await connection.StartAsync();
await connection.InvokeAsync("Watch",id);

foreach (var action in new[]{"start","retry-failed"})
{
    var response = await http.PostAsync($"{path}/{action}",null);
    response.EnsureSuccessStatusCode();
    for(int i=0;;i++)
    {
        if(i>80) throw new TimeoutException();
        await Task.Delay(500);
        var state=await http.GetFromJsonAsync<JsonElement>(path);
        if(state.GetProperty("pending").GetInt32()!=0) continue;
        Console.WriteLine($"{action} {state}");
        if(state.GetProperty("total").GetInt32()!=3 || state.GetProperty("sent").GetInt32()!=(action=="start"?2:3))
            throw new Exception("Sai thống kê");
        break;
    }
}
Console.WriteLine(await http.GetStringAsync(path+"/deliveries"));
foreach(var query in new[]{"{ campaigns { name } }","{ campaigns { id total sent failed } }","{ campaigns { unknown } }"})
{
    var result = await http.PostAsJsonAsync("/graphql",new { query });
    var json=await result.Content.ReadFromJsonAsync<JsonElement>();
    var hasErrors=json.TryGetProperty("errors",out _);
    Console.WriteLine($"GraphQL {json}");
    if(hasErrors!=query.Contains("unknown")) throw new Exception("Unexpected GraphQL response");
}
var rejected=await http.PostAsJsonAsync("/campaigns",draft with { subject=new string('x',151) });
Console.WriteLine($"gRPC validation: {(int)rejected.StatusCode}");
if((int)rejected.StatusCode!=400) throw new Exception("Policy missing");
