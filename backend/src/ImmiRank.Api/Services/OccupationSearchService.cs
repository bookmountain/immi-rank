using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.QueryDsl;
using ImmiRank.Data.Entities;

namespace ImmiRank.Api.Services;

public record OccupationResult(string Code, string Title, bool OnMltssl, bool OnStsol);

public class OccupationSearchService(ElasticsearchClient es)
{
    private const string IndexName = "occupations";

    public async Task IndexOccupationsAsync(IEnumerable<Occupation> occupations)
    {
        // Delete and recreate to avoid duplicates from re-seeding
        var indexExists = await es.Indices.ExistsAsync(IndexName);
        if (indexExists.Exists)
            await es.Indices.DeleteAsync(IndexName);

        var bulk = await es.BulkAsync(b => b
            .Index(IndexName)
            .IndexMany(occupations, (op, o) => op.Id(o.Code)));

        if (bulk.Errors)
            throw new InvalidOperationException("Elasticsearch bulk index had errors");
    }

    public async Task<IList<OccupationResult>> SearchAsync(string query, int maxResults = 10)
    {
        var indexExists = await es.Indices.ExistsAsync(IndexName);
        if (!indexExists.Exists)
            return [];

        var response = await es.SearchAsync<System.Text.Json.JsonElement>(s => s
            .Index(IndexName)
            .Size(maxResults)
            .Query(q => q
                .MultiMatch(mm => mm
                    .Query(query)
                    .Fields(new[] { "title^2", "code" })
                    .Type(TextQueryType.BestFields)
                    .Fuzziness(new Fuzziness("AUTO"))
                )
            )
        );

        if (response.Hits is null)
            return [];

        return response.Hits
            .Select(h => new OccupationResult(
                h.Source!.GetProperty("code").GetString()!,
                h.Source!.GetProperty("title").GetString()!,
                h.Source!.GetProperty("onMltssl").GetBoolean(),
                h.Source!.GetProperty("onStsol").GetBoolean()
            ))
            .ToList();
    }
}
