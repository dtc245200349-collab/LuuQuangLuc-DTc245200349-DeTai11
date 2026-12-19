using GraphQL;
using GraphQL.Types;
using GraphQL.SystemTextJson;
using Npgsql;

record QueryBody(string Query);
static class GraphEndpoint
{
    public static async Task<IResult> Run(QueryBody input, NpgsqlDataSource db)
    {
        if (string.IsNullOrWhiteSpace(input.Query)) return Results.BadRequest();
        var root = new ObjectGraphType { Name = "Query" };
        root.Field<ListGraphType<AutoRegisteringObjectGraphType<Summary>>>("campaigns")
            .ResolveAsync(async _ => await Store.List(db));
        using var schema = new Schema { Query = root };
        var result = await new DocumentExecuter().ExecuteAsync(o =>
        {
            o.Schema = schema;
            o.Query = input.Query;
        });
        return Results.Text(new GraphQLSerializer().Serialize(result),"application/json");
    }
}
