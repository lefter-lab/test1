using FoodyExamPrep2026.DTO;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;

namespace FoodyExamPrep2026;

public class Tests
{
    private const string BaseUrl = "http://144.91.123.158:81";
    private const string UserName = "foodytestvtgecb";
    private const string Password = "Fdca0w8rbkjn!7";

    private static RestClient client = null!;
    private static string? lastCreatedFoodId;

    [OneTimeSetUp]
    public async Task Authenticate()
    {
        using var loginClient = new RestClient(BaseUrl);
        var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
        loginRequest.AddJsonBody(new { userName = UserName, password = Password });

        var loginResponse = await loginClient.ExecuteAsync(loginRequest);

        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
        Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty);

        var json = JsonSerializer.Deserialize<JsonElement>(loginResponse.Content!);
        var token = json.GetProperty("accessToken").GetString();
        Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is missing");

        client = new RestClient(new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token!)
        });
    }

    [OneTimeTearDown]
    public void DisposeClient()
    {
        client?.Dispose();
    }

    [Test, Order(1)]
    public async Task CreateFood_WithRequiredFields_ShouldSucceed()
    {
        var food = new FoodDTO
        {
            Name = "Pizza " + DateTime.Now.Ticks,
            Description = "Tasty pizza with cheese",
            Url = ""
        };
        var request = new RestRequest("/api/Food/Create", Method.Post);
        request.AddJsonBody(food);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        Assert.That(response.Data!.FoodId, Is.Not.Null.And.Not.Empty);

        lastCreatedFoodId = response.Data.FoodId;
    }

    [Test, Order(2)]
    public async Task EditFoodTitle_ShouldSucceed()
    {
        var request = new RestRequest($"/api/Food/Edit/{lastCreatedFoodId}", Method.Patch);
        request.AddJsonBody(new[] { new { path = "/name", op = "replace", value = "Edited pizza" } });

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
    }

    [Test, Order(3)]
    public async Task GetAllFoods_ShouldReturnNonEmptyArray()
    {
        var request = new RestRequest("/api/Food/All", Method.Get);

        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var foods = JsonSerializer.Deserialize<JsonElement>(response.Content!);
        Assert.That(foods.ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(foods.GetArrayLength(), Is.GreaterThan(0));
    }

    [Test, Order(4)]
    public async Task DeleteFood_ShouldSucceed()
    {
        var request = new RestRequest($"/api/Food/Delete/{lastCreatedFoodId}", Method.Delete);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
    }

    [Test, Order(5)]
    public async Task CreateFood_WithoutRequiredFields_ShouldReturnBadRequest()
    {
        var request = new RestRequest("/api/Food/Create", Method.Post);
        request.AddJsonBody(new FoodDTO { Name = "", Description = "" });

        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test, Order(6)]
    public async Task EditNonExistingFood_ShouldReturnNotFound()
    {
        var request = new RestRequest("/api/Food/Edit/112233", Method.Patch);
        request.AddJsonBody(new[] { new { path = "/name", op = "replace", value = "Non-existing" } });

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Data!.Msg, Is.EqualTo("No food revues..."));
    }

    [Test, Order(7)]
    public async Task DeleteNonExistingFood_ShouldReturnNotFound()
    {
        var request = new RestRequest("/api/Food/Delete/112233", Method.Delete);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Data!.Msg, Is.EqualTo("No food revues..."));
    }
}