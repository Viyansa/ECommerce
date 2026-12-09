
```mermaid
erDiagram
    CATEGORIES ||--o{ PRODUCTS : contains
    PRODUCTS ||--o{ ORDER_ITEMS : included_in
    ORDERS ||--o{ ORDER_ITEMS : contains
    CUSTOMERS ||--o{ ORDERS : places
    USERS ||--o| CARTS : owns
    CARTS ||--o{ CART_ITEMS : contains
    PRODUCTS ||--o{ CART_ITEMS : added_to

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

    USERS {
        int UserId PK
    }

    CARTS {
        int CartId PK
        int UserId FK
        datetimeoffset CreatedAt
        datetimeoffset UpdatedAt
    }

    CART_ITEMS {
        int CartItemId PK
        int CartId FK
        int ProductId FK
        int Quantity
        decimal UnitPrice
    }
```
