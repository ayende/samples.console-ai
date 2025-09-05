using System;
using System.Collections.Generic;
using Raven.Client.Documents.Session.TimeSeries;

namespace Chat;

public record ModelAnswer(string Reply, string[] ProductIds, string[] OrderIds);
public record AddToCartArgs(string ProductId, int Quantity);
public record ProductDisplay(string Name, decimal Price, string Category);
public record OrderDisplay(string Date, string Company, decimal Total);


public record Company(
    string Id,
    string ExternalId,
    string Name,
    Contact Contact,
    Address Address,
    string Phone,
    string Fax
);

public record Address(
    string Line1,
    string Line2,
    string City,
    string Region,
    string PostalCode,
    string Country,
    Location Location
);

public record Location(
    double Latitude,
    double Longitude
);

public record Contact(
    string Name,
    string Title
);

public record Category(
    string Id,
    string Name,
    string Description
);

public record Order(
    string Id,
    string Company,
    string Employee,
    DateTime OrderedAt,
    DateTime RequireAt,
    DateTime? ShippedAt,
    Address ShipTo,
    string ShipVia,
    decimal Freight,
    List<OrderLine> Lines
);

public record OrderLine(
    string Product,
    string ProductName,
    decimal PricePerUnit,
    int Quantity,
    decimal Discount
);

public record Product(
    string Id,
    string Name,
    string Supplier,
    string Category,
    string QuantityPerUnit,
    decimal PricePerUnit,
    int UnitsInStock,
    int UnitsOnOrder,
    bool Discontinued,
    int ReorderLevel
);

public record Supplier(
    string Id,
    Contact Contact,
    string Name,
    Address Address,
    string Phone,
    string Fax,
    string HomePage
);

public record Employee(
    string Id,
    string LastName,
    string FirstName,
    string Title,
    Address Address,
    DateTime HiredAt,
    DateTime Birthday,
    string HomePhone,
    string Extension,
    string ReportsTo,
    List<string> Notes,
    List<string> Territories
);

public record Region(
    string Id,
    string Name,
    List<Territory> Territories
);

public record Territory(
    string Code,
    string Name,
    string Area
);

public record Shipper(
    string Id,
    string Name,
    string Phone
);

public record Cart(
    string Id,
    Dictionary<string, CartItem> Items
);

public record CartItem(
    string ProductId,
    string ProductName,
    int Quantity,
    decimal Price
);