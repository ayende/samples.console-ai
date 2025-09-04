using System.Linq;
using Raven.Client.Documents;
using Raven.Client.Documents.AI;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System;
using Orders;

using var store = new DocumentStore
{
    Urls = new[] { "http://localhost:8080" },
    Database = "orders"
};
store.Initialize();

var cartId = "carts/my-cart";
var currentCart = new Orders.Cart();

var conversation = store.AI.Conversation(
    agentId: "orders-agent",
    conversationId: "chats/0000000000000009111-A",
    new AiConversationCreationOptions
    {
        Parameters = new()
        {
            ["company"] = "companies/1-A"
        },
    });

conversation.Handle<AddToCartArgs>("AddToCart", async args =>
{
    using var sess = store.OpenAsyncSession();
    var product = await sess.LoadAsync<Orders.Product>(args.ProductId);
    if (currentCart.Items.TryGetValue(args.ProductId, out var existing))
        existing.Quantity += args.Quantity;
    else
        currentCart.Items[args.ProductId] = new Orders.CartItem { ProductId = args.ProductId, Quantity = args.Quantity, Price = product.PricePerUnit };
    return "Added to cart";
});

var conversationId = "new conversation";
while (true)
{
    using var session = store.OpenAsyncSession();
    currentCart = await session.LoadAsync<Orders.Cart>(cartId) ?? new Orders.Cart { Id = cartId };

    Console.Write($"({conversationId})> ");
    var userInput = Console.ReadLine();
    if (string.Equals(userInput, "exit", StringComparison.OrdinalIgnoreCase))
        break;
    conversation.SetUserPrompt(userInput);
    var result = await conversation.StreamAsync<ModelAnswer>(x => x.Reply, async s =>
    {
        Console.Write(s);
    });
    conversationId = conversation.Id;

    await session.StoreAsync(currentCart);
    await session.SaveChangesAsync();

    Console.WriteLine();
    await PrintResultsAsync(store, result.Answer);
    if (currentCart.Items.Any())
    {
        await PrintCartAsync(store, currentCart);
    }

}

async Task PrintResultsAsync(IDocumentStore store, ModelAnswer answer)
{
    using var session = store.OpenAsyncSession();
    var products = await session.Include<Orders.Product>(x => x.Category).LoadAsync(answer.ProductIds);
    var orders = await session.Include<Orders.Order>(x => x.Company).LoadAsync(answer.OrderIds);

    foreach (var (id, product) in products)
    {
        var category = await session.LoadAsync<Orders.Category>(product.Category);
        Console.WriteLine($"💳 {product.Name} - ${product.PricePerUnit} - {category?.Name ?? product.Category}");
    }

    foreach (var (id, order) in orders)
    {
        decimal total = order.Lines?.Sum(l => l.PricePerUnit * l.Quantity * (1 - l.Discount)) ?? 0;
        var company = await session.LoadAsync<Orders.Company>(order.Company);
        Console.WriteLine($"📦 {order.OrderedAt:yyyy-MM-dd} - {company?.Name ?? order.Company} - Total: ${total + order.Freight}");
    }
}

async Task PrintCartAsync(IDocumentStore store, Orders.Cart cart)
{
    using var session = store.OpenAsyncSession();
    await session.Include<Orders.Product>(x => x.Category)
        .LoadAsync(cart.Items.Keys);// load once to the session

    Console.WriteLine("Cart:");
    decimal total = 0;
    foreach (var (id, item) in cart.Items)
    {
        var product = await session.LoadAsync<Orders.Product>(id);
        var subtotal = item.Price * item.Quantity;
        total += subtotal;
        var category = await session.LoadAsync<Orders.Category>(product.Category);
        var categoryName = category?.Name ?? product.Category;
        Console.WriteLine($"🛒 {product.Name} x{item.Quantity} - ${subtotal} ({categoryName})");
    }
    Console.WriteLine($"Total: ${total}");
}

public record ModelAnswer(string Reply, string[] ProductIds, string[] OrderIds);
public record AddToCartArgs(string ProductId, int Quantity);