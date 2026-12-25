using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;

using FluentAssertions;

using Meilisearch.QueryParameters;
using Meilisearch.Tests.Fixtures;

using Xunit;

namespace Meilisearch.Tests
{
    public abstract class DocumentEditionTests<TFixture> : IAsyncLifetime where TFixture : IndexFixture
    {
        private readonly TFixture _fixture;

        public DocumentEditionTests(TFixture fixture)
        {
            _fixture = fixture;
        }

        public async Task InitializeAsync()
        {
            await _fixture.DeleteAllIndexes();
            await EnableEditDocumentsByFunction();
        }

        public Task DisposeAsync() => Task.CompletedTask;

        [Fact]
        public async Task EditsEveryDocumentWithoutFilter()
        {
            var index = await _fixture.SetUpBasicIndex("EditsEveryDocumentWithoutFilterTest");

            var task = await index.UpdateDocumentsByFunctionAsync(new UpdateDocumentsByFunctionQuery
            {
                Function = "doc.genre = \"edited\""
            });
            task.Type.Should().Be(TaskInfoType.DocumentEdition);
            var finishedTask = await index.WaitForTaskAsync(task.TaskUid);

            finishedTask.Status.Should().Be(TaskInfoStatus.Succeeded);
            var documents = await index.GetDocumentsAsync<Movie>();
            documents.Results.Should().NotBeEmpty().And.OnlyContain(m => m.Genre == "edited");
        }

        [Fact]
        public async Task EditsOnlyFilteredDocumentsUsingContext()
        {
            var index = await _fixture.SetUpBasicIndex("EditsOnlyFilteredDocumentsUsingContextTest");
            var settingsTask = await index.UpdateFilterableAttributesAsync(new[] { "id" });
            await index.WaitForTaskAsync(settingsTask.TaskUid);

            var task = await index.UpdateDocumentsByFunctionAsync(new UpdateDocumentsByFunctionQuery
            {
                Function = "doc.genre = context.new_genre",
                Filter = "id = 12",
                Context = new Dictionary<string, object> { ["new_genre"] = "edited" }
            });
            var finishedTask = await index.WaitForTaskAsync(task.TaskUid);

            finishedTask.Status.Should().Be(TaskInfoStatus.Succeeded);
            var documents = await index.GetDocumentsAsync<Movie>();
            documents.Results.Where(m => m.Genre == "edited").Select(m => m.Id).Should().Equal("12");
        }

        [Fact]
        public async Task DeletesDocumentsSetToUnit()
        {
            var index = await _fixture.SetUpBasicIndex("DeletesDocumentsSetToUnitTest");

            var task = await index.UpdateDocumentsByFunctionAsync(new UpdateDocumentsByFunctionQuery
            {
                Function = "if doc.id == \"12\" { doc = () }"
            });
            var finishedTask = await index.WaitForTaskAsync(task.TaskUid);

            finishedTask.Status.Should().Be(TaskInfoStatus.Succeeded);
            var documents = await index.GetDocumentsAsync<Movie>();
            documents.Results.Should().NotBeEmpty().And.NotContain(m => m.Id == "12");
        }

        [Fact]
        public async Task ThrowsOnInvalidFunction()
        {
            var index = await _fixture.SetUpBasicIndex("ThrowsOnInvalidFunctionTest");

            Func<Task> act = () => index.UpdateDocumentsByFunctionAsync(new UpdateDocumentsByFunctionQuery
            {
                Function = "doc.genre = "
            });

            await act.Should().ThrowAsync<MeilisearchApiError>();
        }

        // The SDK has no helper for this experimental feature, so call the route directly.
        private async Task EnableEditDocumentsByFunction()
        {
            using (var http = new HttpClient { BaseAddress = new Uri(_fixture.MeilisearchAddress()) })
            {
                http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "masterKey");
                var request = new HttpRequestMessage(new HttpMethod("PATCH"), "experimental-features")
                {
                    Content = JsonContent.Create(new { editDocumentsByFunction = true })
                };
                var response = await http.SendAsync(request);
                response.EnsureSuccessStatusCode();
            }
        }
    }
}
