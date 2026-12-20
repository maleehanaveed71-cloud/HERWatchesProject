# HER WATCHES – E-Commerce Web Application

## Project Overview

HER WATCHES is an ASP.NET Core MVC e-commerce web application developed using C#, Entity Framework Core, and Microsoft SQL Server.

The application provides customers with an online platform to browse watches, manage shopping carts, place orders, and manage their accounts. It also provides an administration area for managing products, categories, customers, and orders.

## Technologies Used

- C#
- ASP.NET Core MVC (.NET 10)
- Entity Framework Core
- Microsoft SQL Server
- ASP.NET Core Identity
- HTML, CSS, JavaScript, Bootstrap
- Git and GitHub
- Docker
- GitHub Actions
- GitHub Container Registry (GHCR)

## Main Features

### Customer Features
- Customer registration and login
- Customer account and profile management
- Browse watches and categories
- Search and filter products
- Shopping cart management
- Checkout with Cash on Delivery
- Delivery address management
- Order history and order cancellation
- Product reviews and ratings

### Admin Features
- Admin dashboard
- Product management
- Category management
- Customer management
- Customer order management
- Inventory management
- Sales and order reports

## Database

The project uses Microsoft SQL Server with Entity Framework Core Code First.

Database migrations are included in the `Migrations` folder. They manage database changes, including:

- Initial database and Identity tables
- Products and categories
- Orders and order items
- Delivery addresses
- Persistent customer cart
- Product reviews
- Customer account status
- Order payment details
- Unique and required order numbers

## Version Control – Git and GitHub

Git is used for source code version control, and GitHub hosts the project repository.

Repository: https://github.com/maleehanaveed71-cloud/HERWatchesProject

The project uses Git commits to record development changes. Build files and local configuration files are excluded using `.gitignore`.

## Docker Configuration

A multi-stage Dockerfile is included to:

1. Use the .NET 10 SDK image to restore and publish the application.
2. Use the smaller .NET 10 ASP.NET runtime image.
3. Copy the published application into the final image.
4. Run the application on port 8080.

The `.dockerignore` file excludes unnecessary files from the Docker build context.

## CI/CD – GitHub Actions

A GitHub Actions workflow is configured at:

`.github/workflows/docker-publish.yml`

The workflow performs these tasks:

1. Checks out the repository.
2. Sets up .NET 10.
3. Restores project dependencies.
4. Builds the ASP.NET Core application.
5. Builds the Docker image.
6. Publishes the image to GitHub Container Registry.
7. Starts a temporary SQL Server instance for container testing.
8. Applies Entity Framework Core migrations.
9. Runs the HER WATCHES application container.
10. Checks the application's HTTP response.

The workflow runs on pushes to the `main` branch and pull requests targeting `main`.

## Docker Image

The Docker image is published to GitHub Container Registry.

Image:

`ghcr.io/maleehanaveed71-cloud/herwatchesproject:latest`

## Testing and Verification

The following DevOps checks have been completed successfully through GitHub Actions:

- .NET dependency restoration
- ASP.NET Core application build
- Docker image build and publishing
- SQL Server database migration execution
- Docker container startup
- Application HTTP response verification

The container integration test runs on a GitHub-hosted runner.

No separate automated unit-test project is currently included.

## Security

- Sensitive configuration values are not committed to the repository.
- GitHub Actions uses repository secrets for the temporary SQL Server password.
- Local administrator credentials are configured using .NET User Secrets.
- `.gitignore` excludes local environment and build files.

## Deployment Status

Docker image publishing and cloud-based container testing have been completed using GitHub Actions and GitHub Container Registry.

Public hosting on Azure has not been configured because an Azure student subscription was unavailable.

## Conclusion

HER WATCHES demonstrates the development of an ASP.NET Core MVC e-commerce application together with database management, Git-based version control, Docker containerization, and automated CI/CD workflows using GitHub Actions.