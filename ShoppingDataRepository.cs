using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Raven.Client.Documents;
using Raven.Client.Documents.Session;

namespace Chat;

public class ShoppingDataRepository
{
    private readonly IDocumentStore _store;
    private readonly string _cartId;
    private readonly View _view;

    public ObservableCollection<ProductDisplay> ProductItems { get; } = new();
    public ObservableCollection<OrderDisplay> OrderItems { get; } = new();
    public ObservableCollection<CartItem> CartItems { get; } = new();

    public ShoppingDataRepository(IDocumentStore store, string cartId, View view)
    {
        _store = store;
        _cartId = cartId;
        _view = view;
    }

    public void DisplayModelAnswer(ModelAnswer answer)
    {
        using var session = _store.OpenSession();

        var productItems = LoadProductItems(session, answer.ProductIds);
        var orderItems = LoadOrderItems(session, answer.OrderIds);
        var cartItems = LoadCartItems(session, _cartId);

        ProductItems.Clear();
        foreach (var item in productItems)
            ProductItems.Add(item);

        OrderItems.Clear();
        foreach (var item in orderItems)
            OrderItems.Add(item);

        CartItems.Clear();
        foreach (var item in cartItems)
            CartItems.Add(item);

        _view.RefreshModel(this);
    }

    private List<ProductDisplay> LoadProductItems(IDocumentSession session, string[] productIds)
    {
        if (productIds.Length == 0) return new List<ProductDisplay>();

        var products = session.Include<Product>(p => p.Category).Load(productIds);

        return products.Values.Select(CreateProductItem).ToList();

        ProductDisplay CreateProductItem(Product product)
        {
            var category = session.Load<Category>(product.Category);
            var categoryName = category?.Name ?? product.Category;

            return new ProductDisplay(product.Name, product.PricePerUnit, categoryName);
        }
    }

    private List<OrderDisplay> LoadOrderItems(IDocumentSession session, string[] orderIds)
    {
        if (orderIds.Length == 0) return new List<OrderDisplay>();

        var orders = session.Include<Order>(o => o.Company).Load(orderIds);

        return orders.Values.Select(CreateOrderItem).ToList();

        OrderDisplay CreateOrderItem(Order order)
        {
            var orderDate = order.OrderedAt.ToString("yyyy-MM-dd");
            var company = session.Load<Company>(order.Company);
            var companyName = company?.Name ?? order.Company;
            var orderTotal = CalculateOrderTotal(order);

            return new OrderDisplay(orderDate, companyName, orderTotal);
        }

        decimal CalculateOrderTotal(Order order)
        {
            var linesTotal = order.Lines?.Sum(line =>
                line.PricePerUnit * line.Quantity * (1 - line.Discount)) ?? 0;

            return linesTotal + order.Freight;
        }
    }

    private List<CartItem> LoadCartItems(IDocumentSession session, string cartId)
    {
        var cart = session.Include<Cart>(c => c.Items.Keys).Load(cartId);
        if (cart == null) return [];

        return cart.Items.Values.Select(cartItem => cartItem with
        {
            ProductName = session.Load<Product>(cartItem.ProductId)?.Name ?? cartItem.ProductId
        }).ToList();
    }
}
