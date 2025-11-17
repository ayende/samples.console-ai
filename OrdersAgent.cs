using System.Collections.Generic;
using System.Threading.Tasks;
using Raven.Client.Documents;
using Raven.Client.Documents.Operations.AI.Agents;
using Newtonsoft.Json;
using Chat;

public static class ShoppingAgentConfiguration
{
    public record ProductCatalogSearchParams(List<string> Query);
    public static AiAgentConfiguration GetConfiguration()
    {
        var agentConfig = new AiAgentConfiguration
        {
            Identifier = "shopping-agent",
            Name = "Shopping Agent",
            ConnectionStringName = "OpenAI Chat",
            SystemPrompt = @"
You are an AI assistant for a shopping dashboard application. Your role is to assist users with their shopping-related queries, provide information about their orders, and help them manage their cart.

You have access to their recent orders and the product catalog. You can also perform actions like adding or removing items from the cart.
You can cancel orders if they are not shipped yet. You have no access to personal information outside of the shopping context and should refuse to answer questions about anything except shopping-related topics.
You can answer questions about their orders, suggest products, and help them with any issues they might have.

You should refuse to perform any actions that are not explicitly provided to you as a tool.

Use markdown formatting for your responses. Use `` for any ids (product ids, orders ids, etc.), and __italics__ for names.
Dates should be formatted as YYYY-MM-DD and marked in **bold**
If you are providing a list of items, use bullet points.

",
            SampleObject = JsonConvert.SerializeObject(new ModelAnswer(
                Reply: "Your answer here",
                OrderIds: ["order ids referenced in the answer"],
                ProductIds: ["product ids referenced in the answer"]
            )),
            Queries = [
                new AiAgentToolQuery
                {
                    Name = "RecentOrders",
                    Query = "from Orders where Company = $userId order by OrderedAt desc limit 10",
                    Description = "Get the most recent orders for the current user",
                    ParametersSampleObject = "{}"
                },
                new AiAgentToolQuery
                {
                    Name = "ProductCatalogSearch",
                    Description = "semantic search the store product catalog",
                    Query = "from Products where vector.search(embedding.text(Name), $Query)",
                    ParametersSampleObject = JsonConvert.SerializeObject(new ProductCatalogSearchParams(
                        Query: ["term or phrase to search in the catalog"]
                    )),
                }
            ],
            Parameters = [
                new AiAgentParameter
                {
                    Name = "userId",
                    Description = "The id of the current user, to be used in queries",
                }
            ],
            OutputSchema = "",
            Actions = [
            
                new AiAgentToolAction
                {
                    Name = "AddToCart",
                    Description = "Add a product to the cart for the current user",
                    ParametersSchema = "",
                    ParametersSampleObject = JsonConvert.SerializeObject(new AddToCartArgs(
                        ProductId: "the product id to add to the cart", 
                        Quantity: 1
                    ))
                }
            ],
            
            MaxModelIterationsPerCall = 16
        };

        return agentConfig;
    }

    public static async Task CreateAgentAsync(IDocumentStore documentStore) 
    {
        var agentConfig = GetConfiguration();
        
        try
        {
            await documentStore.AI.CreateAgentAsync(agentConfig);
        }
        catch (System.Exception error)
        {
            System.Console.WriteLine($"❌ Failed to create AI Agent configuration: {error.Message}");
        }
    }
}