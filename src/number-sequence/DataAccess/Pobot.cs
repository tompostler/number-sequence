using Microsoft.Extensions.Options;
using number_sequence.Utilities;
using System.Text;
using System.Text.Json;

namespace number_sequence.DataAccess
{
    /// <summary>
    /// Posts a message to pobot, the same endpoint the pipelines post deploy and release results to.
    /// </summary>
    public sealed class Pobot
    {
        private const string MessageUri = "https://po.tcp.wtf/randommessage";

        /// <summary>The same soft red po gives a title that reads like a failure.</summary>
        public const string Red = "#E74C3C";

        /// <summary>For something that needs watching but is getting better on its own.</summary>
        public const string Orange = "#E67E22";

        private readonly IHttpClientFactory httpClientFactory;
        private readonly Options.Pobot pobotOptions;
        private readonly Options.Email emailOptions;
        private readonly ILogger<Pobot> logger;

        public Pobot(
            IHttpClientFactory httpClientFactory,
            IOptions<Options.Pobot> pobotOptions,
            IOptions<Options.Email> emailOptions,
            ILogger<Pobot> logger)
        {
            this.httpClientFactory = httpClientFactory;
            this.pobotOptions = pobotOptions.Value;
            this.emailOptions = emailOptions.Value;
            this.logger = logger;
        }

        /// <param name="color">A hex color, or null to let po pick one from the title.</param>
        public async Task PostAsync(string title, string description, string color, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrEmpty(this.emailOptions.LocalDevToOverride))
            {
                title = "[LOCALDEV] " + title;
            }
            this.logger.LogInformation($"Posting to pobot ({color ?? "no color"}): {title}\n{description}");

            using HttpRequestMessage request = new(HttpMethod.Post, MessageUri)
            {
                Content = new StringContent(
                    JsonSerializer.Serialize(new Message { Title = title, Description = description, Color = color }, RelaxedJson.Options),
                    Encoding.UTF8,
                    "application/json"),
            };
            request.Headers.Add("x-api-key", this.pobotOptions.ApiKey);

            using HttpClient httpClient = this.httpClientFactory.CreateClient();
            using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
            this.logger.LogInformation($"Response: {response.StatusCode}");
            _ = response.EnsureSuccessStatusCode();
        }

        private sealed class Message
        {
            public string Title { get; set; }
            public string Description { get; set; }
            public string Color { get; set; }
        }
    }
}
