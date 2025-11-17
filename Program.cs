using Raven.Client.Documents;
using Raven.Client.Documents.AI;
using System.Threading.Tasks;
using Chat;
using System;

using var store = new DocumentStore
{
    Urls = ["http://localhost:8080"],
    Database = "orders"
};
store.Initialize();

_ = ShoppingAgentConfiguration.CreateAgentAsync(store);

var view = new View();

var id = Guid.NewGuid().ToString();
var cartId = "carts/" + id;
var conversationId = "chats/" + id;

var conversation = store.AI.Conversation(
    agentId: "shopping-agent",
    conversationId: conversationId,
    new AiConversationCreationOptions
    {
        Parameters = new()
        {
            ["userId"] = "companies/20-A"
        }
    });

conversation.Handle<AddToCartArgs>("AddToCart", args =>
{
    using var session = store.OpenSession();
    var product = session.Load<Product>(args.ProductId);
    var currentCart = session.Load<Cart>(cartId) ?? new Cart(cartId, []);
    if (currentCart.Items.TryGetValue(args.ProductId, out var existing) is false)
    {
        currentCart.Items[args.ProductId] = new CartItem(
            args.ProductId,
            product.Name,
            args.Quantity,
            product.PricePerUnit
        );
    }
    else
    {
        var updatedItem = existing with { Quantity = existing.Quantity + args.Quantity };
        currentCart.Items[args.ProductId] = updatedItem;
    }
    session.Store(currentCart);
    session.SaveChanges();
    return "Added to cart";
});

view.OnPrompt += async userPrompt =>
{
    view.AppendToChat($"> {userPrompt}\n\nAI: ");
    conversation.SetUserPrompt(userPrompt);
    var result = await conversation.StreamAsync<ModelAnswer>(x => x.Reply, s =>
    {
        view.AppendToChat(s);
        return Task.CompletedTask;
    });
    view.AppendToChat($"\n\n");
    var dataRepository = new ShoppingDataRepository(store, cartId, view);
    dataRepository.DisplayModelAnswer(result.Answer);
};

view.Run();