using Azure;
using Azure.AI.OpenAI;
using Azure.AI.Projects;
using Azure.Identity;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

namespace MasteringAgentFramework.Shared;

public static class AgentClientFactory
{
    public static IChatClient CreateChatClient()
    {
        string endpoint = NormalizeAzureOpenAIEndpoint(Environment.GetEnvironmentVariable("AZURE_OPENAI_ENDPOINT") ?? throw new InvalidOperationException("Missing required setting 'AZURE_OPENAI_ENDPOINT'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable."));
        string deployment = Environment.GetEnvironmentVariable("AZURE_OPENAI_DEPLOYMENT") ?? throw new InvalidOperationException("Missing required setting 'AZURE_OPENAI_DEPLOYMENT'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        AzureCliCredential credential = new();
        AzureOpenAIClientOptions options = new(AzureOpenAIClientOptions.ServiceVersion.V2024_10_21);
        AzureOpenAIClient azureClient = new(new Uri(endpoint), credential, options);
        return azureClient.GetChatClient(deployment).AsIChatClient();
    }

    public static IChatClient CreateOpenRouterChatClient()
    {
        string openRouterApiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY") ??
            throw new InvalidOperationException("Missing required setting 'OPENROUTER_API_KEY'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        string openRouterEndpoint = Environment.GetEnvironmentVariable("OPENROUTER_ENDPOINT") ??
            throw new InvalidOperationException("Missing required setting 'OPENROUTER_ENDPOINT'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        string model = Environment.GetEnvironmentVariable("OPENROUTER_MODEL") ??
            throw new InvalidOperationException("Missing required setting 'OPENROUTER_MODEL'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        OpenAIClient client = new(new ApiKeyCredential(openRouterApiKey), new OpenAIClientOptions
        {
            Endpoint = new Uri(openRouterEndpoint),
        });

        return client.GetChatClient(model).AsIChatClient();
    }

    public static IChatClient CreateHuggingFaceChatClient()
    {
        string huggingFaceApiKey = Environment.GetEnvironmentVariable("HUGGINGFACE_API_KEY") ??
            throw new InvalidOperationException("Missing required setting 'HUGGINGFACE_API_KEY'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        string huggingFaceEndpoint = Environment.GetEnvironmentVariable("HUGGINGFACE_ENDPOINT") ??
            throw new InvalidOperationException("Missing required setting 'HUGGINGFACE_ENDPOINT'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        string model = Environment.GetEnvironmentVariable("HUGGINGFACE_MODEL") ??
            throw new InvalidOperationException("Missing required setting 'HUGGINGFACE_MODEL'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        OpenAIClient client = new(new ApiKeyCredential(huggingFaceApiKey), new OpenAIClientOptions
        {
            Endpoint = new Uri(huggingFaceEndpoint),
        });

        return client.GetChatClient(model).AsIChatClient();
    }

    public static IChatClient CreateDockerHostedChatClient()
    {
        // Local Docker model runner endpoint (default: localhost:12434)
        string endpoint = GetEnvironmentVariableOrDefault("DOCKER_MODEL_ENDPOINT", "http://localhost:12434/engines/v1");
        string modelName = GetEnvironmentVariableOrDefault("DOCKER_MODEL_NAME", "ai/llama3.2");

        // Create an OpenAI-compatible client for the Docker model runner
        // The Docker model runner doesn't require authentication
        var openAIClient = new OpenAIClient(
            new ApiKeyCredential("not-needed"),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(endpoint)
            });

        return openAIClient.GetChatClient(modelName).AsIChatClient();
    }


    public static AIAgent CreateFoundryProjectAgent(string instructions, string name)
    {
        string projectEndpoint = Environment.GetEnvironmentVariable("AZURE_AI_PROJECT_ENDPOINT") ?? throw new InvalidOperationException("Missing required setting 'AZURE_AI_PROJECT_ENDPOINT'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");
        string deploymentName = Environment.GetEnvironmentVariable("AZURE_AI_MODEL_DEPLOYMENT_NAME") ?? throw new InvalidOperationException("Missing required setting 'AZURE_AI_MODEL_DEPLOYMENT_NAME'. Set it in appsettings.json, the repo-root .env file, user secrets for src\\Shared, or an environment variable.");

        AIAgent agent = new AIProjectClient(new Uri(projectEndpoint), new AzureCliCredential())
            .AsAIAgent(model: deploymentName, instructions: instructions, name: name);

        return agent;
    }

    private static string NormalizeAzureOpenAIEndpoint(string endpoint)
    {
        // Portal pages show several endpoint forms; the SDK appends its own path, so longer forms can produce invalid URLs and 404s.
        string normalized = endpoint.Trim();
        string[] suffixes =
        [
            "/openai/v1/responses",
            "/openai/v1",
            "/responses",
            "/openai"
        ];

        while (true)
        {
            string trimmed = normalized.TrimEnd('/');

            if (trimmed.Length != normalized.Length)
            {
                normalized = trimmed;
                continue;
            }

            string? matchedSuffix = suffixes.FirstOrDefault(
                suffix => normalized.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));

            if (matchedSuffix is null)
            {
                return normalized;
            }

            normalized = normalized[..^matchedSuffix.Length].TrimEnd('/');
        }
    }

    private static string GetEnvironmentVariableOrDefault(string name, string defaultValue)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }
}
