# E-Commerce Microservices - Database Design

## Database Architecture
| Database | Tables |
|---|---|
| IdentityDB | Users, Roles |
| ProductDB | Products, Categories |
| CartDB | Carts, CartItems |
| OrderDB | Orders, OrderItems |
| PaymentDB | Payments |
| InventoryDB | Inventory |

## Entity Relationships
- Roles 1-to-many Users
- Categories 1-to-many Products
- Users 1-to-1 Carts
- Carts 1-to-many CartItems
- Orders 1-to-many OrderItems
- ProductId and UserId references across services are logical references, not cross-database foreign keys.

## Normalization
### First Normal Form (1NF)
- Each column stores a single value.
- Each table has a primary key.
### Second Normal Form (2NF)
- Non-key attributes depend on the complete primary key.
- Related entities are maintained in separate tables.
### Third Normal Form (3NF)
- Roles and Users are separated.
- Categories and Products are separated.
- Orders and OrderItems are separated.

## Database Constraints
- Primary keys identify records uniquely.
- Foreign keys maintain relationships within each database.
- Unique constraints prevent duplicate values.
- Check constraints validate prices and quantities.
- Default constraints provide initial values.

## Implementation Status
- IdentityDB and ProductDB created.
- EF Core DbContexts configured.
- Database connectivity tests passed: 3/3.
- Initial EF Core migrations generated and pending schema reconciliation.
