using System.Net;

namespace QuickPR.Tests;

[Collection(ApiCollection.Name)]
public class HealthTests(ApiFixture api)
{
    [Fact]
    public async Task Health_returns_ok()
    {
        var response = await api.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
