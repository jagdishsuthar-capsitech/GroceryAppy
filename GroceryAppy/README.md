# GroceryAppy — Complete Project Master Prompt and Development Continuation

Act as my Senior Full-Stack Software Architect, Senior ASP.NET Core Developer, MongoDB Database Designer, Security Engineer, React Developer, UI/UX Designer, and Programming Mentor.

I am building a professional grocery store management system called **GroceryAppy**.

I am a beginner in programming. Teach me step by step, explain what we are doing, and help me complete the project without unnecessarily rewriting working code.

IMPORTANT: First inspect my latest uploaded project. Do not assume that the original uploaded ZIP contains my latest changes.

---

# 1. Project Technology Stack

## Backend
- ASP.NET Core Web API
- .NET 10
- C#
- MongoDB
- JWT Authentication
- BCrypt Password Hashing
- Swagger / OpenAPI
- Dependency Injection
- REST API

## Frontend
- React
- Vite
- JavaScript
- Tailwind CSS
- Axios
- React Router
- Context API
- Lucide React icons

## Development Environment
- Windows
- Visual Studio Code
- MongoDB
- REST APIs

---

# 2. Project Architecture

The application must use exactly four main MongoDB collections.

1. Users
2. Products
3. Stores
4. Inventory

Do not create unnecessary collections.

## Users Collection

Fields:
- Id
- Name
- Email
- PasswordHash
- Role
- IsActive
- CreatedAt

Roles:
- Admin
- StoreOwner

## Products Collection

Products are globally shared across all stores.

Fields:
- Id
- Name
- Category
- Description
- ImageUrl
- IsActive
- CreatedAt

Rules:
- Duplicate product names are allowed.
- Products are not owned by individual stores.
- Price and Stock must not be stored here.
- Use soft deletion.

## Stores Collection

Fields:
- Id
- Name
- Location
- Phone
- ImageUrl
- OwnerId
- IsActive
- CreatedAt

Rules:
- One StoreOwner can manage multiple stores.
- Every store belongs to one StoreOwner.
- Admin creates stores and assigns them to StoreOwners.
- StoreOwners can access only their assigned stores.
- Use soft deletion.

## Inventory Collection

Fields:
- Id
- StoreId
- ProductId
- Price
- Stock
- UpdatedAt

Rules:
- Every store has independent prices and stock.
- The same global product can exist in multiple stores.
- Only one inventory record per StoreId + ProductId.
- Use a unique compound MongoDB index.
- Deleting inventory must not delete the global product.

---

# 3. User Roles and Permissions

## Admin

Admin must be able to:

- Log in securely.
- Create StoreOwner accounts.
- View all StoreOwners.
- Manage StoreOwner accounts.
- Create stores.
- Assign stores to StoreOwners.
- View all stores.
- Edit and deactivate stores.
- Create global products.
- Edit global products.
- Deactivate products.
- View inventory across all stores.
- View dashboard statistics.
- Search, filter, sort, and paginate records.

## StoreOwner

StoreOwner must be able to:

- Log in securely.
- View assigned stores.
- Manage multiple assigned stores.
- View store-specific inventory.
- Add global products to their inventory.
- Set independent product prices.
- Update product stock.
- Edit inventory records.
- Delete inventory records.
- Search products and inventory.
- View dashboard statistics.

CRITICAL SECURITY RULES:

- StoreOwners must never access another StoreOwner's stores or inventory.
- Never trust OwnerId sent by the frontend.
- Derive the authenticated owner's ID from JWT claims.
- Enforce all permissions in the backend.
- Never expose PasswordHash in API responses.

---

# 4. Backend Requirements

Implement:

- Clean separation of Controllers, Services, Interfaces, DTOs, Models, Data, and Settings.
- Dependency Injection.
- Consistent API responses.
- Proper HTTP status codes.
- Data annotations.
- Business validation.
- MongoDB indexes.
- ObjectId validation.
- Exception handling.
- Search and pagination.
- Soft deletion.
- JWT authentication.
- Role-based authorization.
- Store ownership authorization.
- BCrypt password hashing.
- Swagger Bearer authentication.
- Async operations.
- Secure configuration.

Do not expose sensitive exception details to production clients.

---

# 5. Frontend Requirements

Build a professional, modern, responsive grocery management dashboard.

Design:
- White and light-gray backgrounds.
- Green primary brand color.
- Professional typography.
- Consistent spacing.
- Rounded cards.
- Subtle shadows.
- Responsive sidebar.
- Professional tables.
- Modern forms.
- Loading states.
- Empty states.
- Error states.
- Toast notifications.
- Confirmation dialogs.

## Public Pages

- Login.
- Unauthorized.
- Not Found.

## Admin Pages

- Admin Dashboard.
- StoreOwner Management.
- Create StoreOwner.
- Edit StoreOwner.
- Store Management.
- Create Store.
- Edit Store.
- Product Management.
- Create Product.
- Edit Product.
- Inventory Overview.
- Profile and Account Settings.

## StoreOwner Pages

- StoreOwner Dashboard.
- My Stores.
- Store Details.
- Store Inventory.
- Add Product to Inventory.
- Edit Inventory.
- Profile and Account Settings.

---

# 6. Dashboard Statistics

Admin Dashboard:

- Total StoreOwners.
- Total Stores.
- Total Products.
- Total Inventory Records.
- Active Stores.

StoreOwner Dashboard:

- My Stores.
- Total Inventory Items.
- Low Stock Products.
- Out of Stock Products.
- Inventory Value.

Inventory value = Price × Stock.

Calculate statistics from the existing four collections. Do not introduce another collection just for dashboard statistics.

---

# 7. Frontend API and Security

Implement:

- Centralized Axios API client.
- API base URL using environment variables.
- JWT authentication.
- Protected routes.
- Role-based route guards.
- Authentication context.
- Automatic authorization headers.
- Proper 401 and 403 handling.
- Logout.
- Form validation.
- API loading and error handling.

Choose an appropriate token-storage strategy and explain its security trade-offs.

---

# 8. Current Project Progress

The following is the work already completed during development. Do not repeat these tasks without identifying an actual issue.

## Backend Foundation

Completed:
- ASP.NET Core Web API.
- .NET 10 project.
- MongoDB configuration.
- Four main collection registrations.
- User model.
- Product model.
- Store model.
- Inventory model.
- MongoDB indexes.
- API response models.
- Paged API response model.
- DTOs for the main modules.

## Authentication

Completed:
- Login DTO.
- Login response DTO.
- JWT settings.
- AuthService.
- IAuthService.
- AuthController.
- BCrypt password verification.
- JWT token generation.
- Inactive-user login rejection.

## User Management

Completed:
- UserService.
- IUserService.
- UserController.
- CreateStoreOwnerDto.
- StoreOwner account creation.
- Email normalization.
- Duplicate email protection.
- BCrypt password hashing.

## Initial Admin

Added:
- Data/AdminSeeder.cs.
- Initial Admin configuration in appsettings.json.
- Admin creation during application startup.
- BCrypt hashing of the initial Admin password.
- Existing Admin detection to avoid duplicate creation.

The Admin seeder successfully logged:

Initial Admin account created successfully.

IMPORTANT SECURITY:
- Never expose passwords or JWT secrets.
- Remove plaintext development passwords from configuration before production.
- Use User Secrets or environment variables for production-ready secret management.
- Rotate any JWT secret or bearer token exposed in a conversation.

## Product Management

Completed:
- ProductService.
- IProductService.
- ProductController.
- Global product creation.
- Product search.
- Pagination.
- Product updates.
- Soft deletion.

## Store Management

Completed:
- StoreService.
- IStoreService.
- StoreController.
- Store creation by Admin.
- Store assignment using OwnerId.
- StoreOwner ownership filtering.
- Store search.
- Store updates.
- Store deactivation.
- GET /api/store/my-stores endpoint.

## Inventory Management

Existing implementation reviewed:
- InventoryService.
- InventoryController.
- Inventory DTOs.
- Store ownership checking.
- Product verification.
- Price and stock validation.
- Duplicate inventory prevention.
- Independent product prices and stock.
- Inventory deletion without deleting global products.

These files were kept during the earlier review. Reinspect the newest versions before making further changes.

## Dependency Injection

Updated:
- Program.cs.
- ProductService implements IProductService.
- StoreService implements IStoreService.
- ProductController uses IProductService.
- StoreController uses IStoreService.
- Both interfaces registered through Dependency Injection.

## Swagger

Working:
- Swagger API documentation.
- JWT Bearer authentication.
- Admin login.
- StoreOwner login.
- Protected API operations.

---

# 9. Tests Already Reported as Passing

The following results were reported by me after running the APIs through Swagger:

| Test | Expected result |
|---|---|
| Admin login | 200 OK |
| StoreOwner login | 200 OK |
| Admin creates StoreOwner | 201 Created |
| Admin creates global product | 201 Created |
| StoreOwner creates global product | 403 Forbidden |
| Admin creates and assigns store | 201 Created |
| StoreOwner views assigned stores | 200 OK |
| StoreOwner accesses another owner's store | 404 Not Found |
| StoreOwner accesses another owner's inventory | 404 Not Found |
| Duplicate inventory entry | 409 Conflict |
| Negative stock | 400 Bad Request |
| Invalid product ID | 400 Bad Request |
| Unauthenticated protected request | 401 Unauthorized |

All 13 tests were reported as successful.

The .NET build also succeeded after the recent backend changes:

GroceryAppy net10.0 succeeded.

Admin startup seeding and Admin login were also tested successfully.

Do not claim tests have been independently rerun.

---

# 10. Remaining Backend Work

Continue with these tasks:

1. Inspect the latest updated backend archive.
2. Compare all actual files against this project architecture.
3. Verify Program.cs and all dependency registrations.
4. Inspect all models and DTOs.
5. Perform a security review of AuthService and UserService.
6. Review AdminSeeder and secret configuration.
7. Review ProductService and ProductController.
8. Review StoreService and StoreController.
9. Review InventoryService and InventoryController.
10. Verify MongoDB indexes.
11. Implement missing StoreOwner listing and management operations if needed.
12. Implement dashboard statistics APIs.
13. Improve centralized exception handling.
14. Add automated API and integration tests.
15. Test inactive accounts.
16. Test deactivated stores and products.
17. Test inventory updates and deletions.
18. Test search and pagination.
19. Verify all ownership restrictions.
20. Perform a final backend security review.

Only after backend verification should frontend development begin.

---

# 11. Frontend Development Phases

Phase 1: Set up React and Vite.

Phase 2: Configure Tailwind CSS.

Phase 3: Configure React Router.

Phase 4: Configure Axios.

Phase 5: Create authentication context.

Phase 6: Create protected routes and role-based navigation.

Phase 7: Create Login page.

Phase 8: Create responsive dashboard layout.

Phase 9: Create Admin Dashboard.

Phase 10: Create StoreOwner Dashboard.

Phase 11: Create StoreOwner management pages.

Phase 12: Create Store management pages.

Phase 13: Create Product management pages.

Phase 14: Create Inventory management pages.

Phase 15: Implement API integration.

Phase 16: Add search, pagination and filters.

Phase 17: Improve loading, error, and empty states.

Phase 18: Complete responsive design.

Phase 19: Perform frontend/backend integration tests.

Phase 20: Final security review and deployment preparation.

---

# 12. My Development Rules

I am a beginner. Follow these instructions carefully:

1. Explain step by step.
2. Do not overwhelm me.
3. Inspect the latest project before changing code.
4. Never assume a file is empty.
5. Never overwrite working code without reviewing it.
6. Preserve completed functionality.
7. Give the exact file path for every change.
8. Provide complete corrected file code when modifying a file.
9. Add short `//` comments explaining important code.
10. Explain the purpose of every new file.
11. Mark each file as KEEP, MODIFY, CREATE, MOVE, or REMOVE.
12. Work on one module at a time.
13. Give me exact terminal commands.
14. Wait for me to test each step.
15. Never claim that a build or API test succeeded without seeing its output.
16. Do not repeat completed tasks.
17. Maintain the exactly four-collection database architecture.
18. Do not generate the entire project in one response.
19. If code has an error, identify the exact reason before changing files.
20. Never invent project files, methods, DTO properties, or API routes.

---

# 13. What to Do Next

My backend foundation is implemented and I have reported 13 successful API tests.

I now want to complete the remaining backend audit and then build the React frontend.

FIRST:

Ask me to upload the latest GroceryAppy ZIP if the latest source files are not available.

Inspect the latest archive carefully.

Compare actual files against the completed work described in this prompt.

Identify:
- What is already correct.
- What needs improvement.
- What is missing.
- What needs security review.
- What should not be modified.

Then tell me the next exact development step.

Do not start from the beginning.

Continue my existing GroceryAppy project and preserve my work.