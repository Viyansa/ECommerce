
```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : contains
    PRODUCTS ||--o{ ORDER_ITEMS : included_in
    ORDERS ||--o{ ORDER_ITEMS : contains
    CUSTOMERS ||--o{ ORDERS : places

    CATEGORIES {
        int CategoryId PK
        string CategoryName
    }

    PRODUCTS {
        int ProductId PK
        string ProductName
        decimal Price
        int Stock
        int CategoryId FK
    }

    CUSTOMERS {
        int CustomerId PK
        string CustomerName
        string Email
    }

    ORDERS {
        int OrderId PK
        datetime OrderDate
        int CustomerId FK
    }

    ORDER_ITEMS {
        int OrderItemId PK
        int Quantity
        decimal UnitPrice
        int OrderId FK
        int ProductId FK
    }
```
