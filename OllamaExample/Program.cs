using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;

namespace OllamaConsoleApp
{
    public class OllamaMessage
    {
        public string Role { get; set; }
        public string Content { get; set; }
    }

    public class OllamaResponse
    {
        public string Model { get; set; }
        public DateTime Created_At { get; set; }
        public OllamaMessage Message { get; set; }
        public bool Done { get; set; }
        public string Done_Reason { get; set; }
    }

    class Program
    {
        static async Task Main(string[] args)
        {
            var client = new HttpClient { BaseAddress = new Uri("http://localhost:11434/") };

            Console.WriteLine("Enter your prompt:");
            var prompt = Console.ReadLine();

            bool useStreaming = false;

            var request = new
            {
                model = "phi3", 
                stream = useStreaming,
                messages = new[]
                {
                    new { role = "user", content = prompt }
                }
            };

            var json = JsonSerializer.Serialize(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            if (!useStreaming)
            {
                var response = await client.PostAsync("api/chat", content);
                var responseContent = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var result = JsonSerializer.Deserialize<OllamaResponse>(responseContent, options);

                Console.WriteLine("\nModel reply:");
                Console.WriteLine(result?.Message?.Content ?? "No response");
            }
            else
            {
                var httpRequest = new HttpRequestMessage(HttpMethod.Post, "api/chat")
                {
                    Content = content
                };

                using var response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead);
                using var stream = await response.Content.ReadAsStreamAsync();
                using var reader = new StreamReader(stream);

                var finalReply = new StringBuilder();
                Console.WriteLine("\nModel reply:");

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var chunk = JsonSerializer.Deserialize<OllamaResponse>(line);
                    if (chunk?.Message?.Content != null)
                    {
                        Console.Write(chunk.Message.Content);
                        finalReply.Append(chunk.Message.Content);
                    }
                }

                Console.WriteLine("\n\n--- End of reply ---");
                Console.WriteLine($"Full reply: {finalReply}");
            }
        }
    }
}