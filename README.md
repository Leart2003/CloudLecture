# CloudLecture

CloudLecture is a full-stack lecture and video management application. It combines an ASP.NET Core Web API backend with a React and Vite frontend.

## Features

- User authentication through cookie-based ASP.NET Core authentication
- Video upload and processing workflows
- REST API endpoints exposed with Swagger in development
- SQL Server integration through Entity Framework Core
- Separation between API, application, domain, and infrastructure layers
- React-based browser client

## Technology Stack

### Backend

- C# and .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- Swagger / OpenAPI
- Cookie authentication

### Frontend

- React 19
- Vite 8
- JavaScript
- ESLint

## Project Structure

```text
UniBot/          ASP.NET Core Web API project
Application/     Application services, DTOs, and interfaces
Domain/          Domain entities
Infrastructure/  Database context, migrations, and infrastructure services
client/          React and Vite frontend
```

## Prerequisites

- .NET 10 SDK
- Node.js and npm
- A SQL Server database or Azure SQL database

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/Leart2003/CloudLecture.git
cd CloudLecture
```

### 2. Configure the backend database

Set the `DefaultConnection` value in `UniBot/appsettings.json`, or use a local .NET user-secrets configuration:

```bash
dotnet user-secrets init --project UniBot/CloudLecture.csproj
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING" --project UniBot/CloudLecture.csproj
```

Do not commit real database credentials to source control.

### 3. Start the API

```bash
dotnet restore UniBot.slnx
dotnet run --project UniBot/CloudLecture.csproj
```

The backend uses HTTPS and enables Swagger UI in the development environment.

### 4. Start the React client

```bash
cd client
npm install
npm run dev
```

The Vite client is configured to communicate with the backend at `http://localhost:5173` through the API CORS policy.

## Available API Areas

The backend contains controllers for:

- Authentication
- Video management and upload workflows

API documentation is available through Swagger UI while the application is running in development mode.

## Frontend Commands

Run these commands from the `client` directory:

```bash
npm run dev      # Start the development server
npm run build    # Build the production bundle
npm run lint     # Run ESLint
npm run preview  # Preview the production build
```

## Database

Entity Framework Core migrations are stored in `Infrastructure/Migrations`. You can apply migrations from the solution root:

```bash
dotnet ef database update --project Infrastructure/Infrastructure.csproj --startup-project UniBot/CloudLecture.csproj
```

## License

No license has been specified for this repository.
