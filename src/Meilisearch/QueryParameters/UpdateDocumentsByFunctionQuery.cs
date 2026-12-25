using System.Text.Json.Serialization;

namespace Meilisearch.QueryParameters
{
    /// <summary>
    /// Parameters to edit documents by function.
    /// </summary>
    public class UpdateDocumentsByFunctionQuery
    {
        /// <summary>
        /// Gets or sets the RHAI function applied to each document, available as the <c>doc</c> variable.
        /// Setting <c>doc</c> to <c>()</c> deletes the document. Required.
        /// </summary>
        [JsonPropertyName("function")]
        public string Function { get; set; }

        /// <summary>
        /// Gets or sets the filter selecting the documents to edit, as a string or an array.
        /// All documents are edited when omitted. Filtered attributes must be filterable.
        /// </summary>
        [JsonPropertyName("filter")]
        public object Filter { get; set; }

        /// <summary>
        /// Gets or sets the data exposed to the function as the <c>context</c> variable. Must serialize to a JSON object.
        /// Property names are converted to camelCase; dictionary keys are sent unchanged.
        /// </summary>
        [JsonPropertyName("context")]
        public object Context { get; set; }
    }
}
