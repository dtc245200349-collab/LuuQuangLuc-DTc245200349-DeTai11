using Notify;
using Grpc.Core;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
var app = builder.Build();
app.MapGrpcService<PolicyService>();
app.Run();

class PolicyService : Policy.PolicyBase
{
    public override Task<Decision> Check(Content request, ServerCallContext context)
    {
        bool ok = request.Subject.Length <= 150 && request.Body.Length <= 5000;
        return Task.FromResult(new Decision { Allowed = ok, Reason = ok ? "" : "Tối đa 150 ký tự tiêu đề và 5000 ký tự nội dung" });
    }
}
