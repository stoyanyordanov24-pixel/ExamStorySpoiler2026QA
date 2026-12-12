using System.Net;
using System.Text.Json.Serialization;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using StorySpoil_API.DTO;

namespace StorySpoil_API
{
    public class AuthenticationDTO
    {
        [JsonPropertyName("accessToken")]
        public string? AccessToken { get; set; }
    }

    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";
        private const string Username = "stoyan87";
        private const string Password = "123456";

        private static RestClient client = null!;
        public static string? StoryId { get; private set; }

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = Username,
                password = Password
            });

            RestResponse<AuthenticationDTO> loginResponse =
                await loginClient.ExecuteAsync<AuthenticationDTO>(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Authentication failed: {(int)loginResponse.StatusCode} {loginResponse.StatusDescription} - {loginResponse.Content}");
            Assert.That(loginResponse.Data, Is.Not.Null, "Authentication response data is null.");
            Assert.That(loginResponse.Data!.AccessToken, Is.Not.Null.And.Not.Empty,
                $"Access token is missing. Raw response: {loginResponse.Content}");

            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(loginResponse.Data.AccessToken!)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStory_ReturnsCreatedAndStoryId()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = $"Test story {Guid.NewGuid():N}",
                Description = "A story created by the API test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response =
                await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                $"Expected 201 Created, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Data, Is.Not.Null, $"Response data is null. Raw content: {response.Content}");
            Assert.That(response.Data!.StoryId, Is.Not.Null.And.Not.Empty,
                $"StoryId was not returned. Raw content: {response.Content}");
            Assert.That(response.Data.Msg, Is.EqualTo("Successfully created!"));

            StoryId = response.Data.StoryId;
        }
        [Test, Order(2)]
        public async Task EditStorySpoiler_WithCreatedStoryId_ReturnsOk()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "StoryId from creation test is missing.");

            var request = new RestRequest($"/api/Story/Edit/{StoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = $"Edited story spoiler {Guid.NewGuid():N}",
                Description = "Updated story spoiler description.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Expected 200 OK, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Data, Is.Not.Null, $"Response data is null. Raw content: {response.Content}");
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }
        [Test, Order(3)]
        public async Task GetAllStorySpoilers_ReturnsOkAndNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);
            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Expected 200 OK, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty, "Response body is empty.");

            using var doc = System.Text.Json.JsonDocument.Parse(response.Content!);
            Assert.That(doc.RootElement.ValueKind, Is.EqualTo(System.Text.Json.JsonValueKind.Array),
                $"Expected a JSON array, got {doc.RootElement.ValueKind}. Content: {response.Content}");
            Assert.That(doc.RootElement.GetArrayLength(), Is.GreaterThan(0),
                "Expected a non-empty array of story spoilers.");
        }
        [Test, Order(4)]
        public async Task DeleteStorySpoiler_WithCreatedStoryId_ReturnsOk()
        {
            Assert.That(StoryId, Is.Not.Null.And.Not.Empty, "StoryId from creation test is missing.");

            var request = new RestRequest($"/api/Story/Delete/{StoryId}", Method.Delete);
            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                $"Expected 200 OK, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Data, Is.Not.Null, $"Response data is null. Raw content: {response.Content}");
            Assert.That(response.Data!.Msg, Is.EqualTo("Deleted successfully!"));
        }
        [Test, Order(5)]
        public async Task CreateStorySpoiler_WithoutRequiredFields_ReturnsBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"Expected 400 BadRequest, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
        }
        [Test, Order(6)]
        public async Task EditStorySpoiler_NonExistingStoryId_ReturnsNotFound()
        {
            const string nonExistingStoryId = "non-existing-id-000000";
            var request = new RestRequest($"/api/Story/Edit/{nonExistingStoryId}", Method.Put);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Non-existing story spoiler",
                Description = "Attempting to edit a story that does not exist.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                $"Expected 404 NotFound, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Data, Is.Not.Null, $"Response data is null. Raw content: {response.Content}");
            Assert.That(response.Data!.Msg, Is.EqualTo("No spoilers..."));
        }
        [Test, Order(7)]
        public async Task DeleteStorySpoiler_NonExistingStoryId_ReturnsBadRequest()
        {
            const string nonExistingStoryId = "non-existing-id-000000";
            var request = new RestRequest($"/api/Story/Delete/{nonExistingStoryId}", Method.Delete);

            RestResponse<ApiResponseDTO> response = await client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                $"Expected 400 BadRequest, got {(int)response.StatusCode} ({response.StatusCode}). Content: {response.Content}");
            Assert.That(response.Data, Is.Not.Null, $"Response data is null. Raw content: {response.Content}");
            Assert.That(response.Data!.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
        }       
    }
}