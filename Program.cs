using System.Linq;
using Raven.Client.Documents;
using Raven.Client.Documents.AI;
using System.Threading.Tasks;
using Terminal.Gui;
using Orders;
using Chat;
using Terminal.Gui.Input;
using System;

using var store = new DocumentStore
{
    Urls = ["http://localhost:8080"],
    Database = "orders"
};
store.Initialize();

var view = new View();

var cartId = "carts/mine";
var conversationId = "chats/";

var conversation = store.AI.Conversation(
    agentId: "orders-agent",
    conversationId: conversationId,
    new AiConversationCreationOptions
    {
        Parameters = new()
        {
            ["company"] = "companies/1-A"
        }
    });

conversation.Handle<AddToCartArgs>("AddToCart", args =>
{
    using var session = store.OpenSession();
    var product = session.Load<Product>(args.ProductId);
    var currentCart = session.Load<Cart>(cartId) ?? new Cart
    {
        Id = cartId,
        Items = []
    };
    if (currentCart.Items.TryGetValue(args.ProductId, out var existing) is false)
    {
        currentCart.Items[args.ProductId] = new Orders.CartItem
        {
            ProductId = args.ProductId,
            Quantity = args.Quantity,
            Price = product.PricePerUnit
        };
    }
    else
    {
        existing.Quantity += args.Quantity;
    }
    session.Store(currentCart);
    session.SaveChanges();
    return "Added to cart";
});



void DisplayModelAnswer(ModelAnswer answer)
{
    using var session = store.OpenSession();
    var products = session.Include<Product>(x => x.Category).Load(answer.ProductIds);
    var orders = session.Include<Order>(x => x.Company).Load(answer.OrderIds);
    var currentCart = session.Include<Cart>(x => x.Items.Keys).Load(cartId) ?? new Cart
    {
        Id = cartId,
        Items = []
    };

    var productItems = products.Values.Select(p =>
    {
        var category = session.Load<Category>(p.Category);
        return new ProductItem(p.Name, p.PricePerUnit, category?.Name ?? p.Category);
    }).ToList();

    var orderItems = orders.Values.Select(o =>
    {
        decimal total = o.Lines?.Sum(l => l.PricePerUnit * l.Quantity * (1 - l.Discount)) ?? 0;
        var company = session.Load<Company>(o.Company);
        return new OrderItem(o.OrderedAt.ToString("yyyy-MM-dd"), company?.Name ?? o.Company, total + o.Freight);
    }).ToList();
    var cartItems = currentCart.Items.Values.Select(i =>
    {
        var product = session.Load<Product>(i.ProductId);
        return new CartItem(product?.Name ?? i.ProductId, i.Quantity, i.Price);
    }).ToList();
    view.UpdateLists(productItems, orderItems, cartItems);
}

view.InputKeyDown += (sender, key) =>
{
    if (key != Key.Enter)
        return;

    var userPrompt = view.ConsumeInputText();
    view.AppendToChat($"> {userPrompt}\n\nAI: ");

    Task.Run(async () =>
    {
        try
        {
            conversation.SetUserPrompt(userPrompt);
            var result = await conversation.StreamAsync<ModelAnswer>(x => x.Reply, s =>
            {
                view.AppendToChat(s);
                return Task.CompletedTask;
            });
            view.AppendToChat($"\n\n");
            DisplayModelAnswer(result.Answer);
        }
        catch (Exception ex)
        {
            view.AppendToChat($"\nError: {ex}\n");
        }
        finally
        {
            view.EnableChatInput();
        }
    });
};

view.Run();


public record ModelAnswer(string Reply, string[] ProductIds, string[] OrderIds);
public record AddToCartArgs(string ProductId, int Quantity);
public record CartItem(string Name, int Quantity, decimal Price);
public record ProductItem(string Name, decimal Price, string Category);
public record OrderItem(string Date, string Company, decimal Total);
