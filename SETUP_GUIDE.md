# No Dues Enhancement System - Setup Guide

## Quick Start Guide

This guide will help you set up and run the No Dues Enhancement System on your local machine.

## Prerequisites

Before you begin, ensure you have the following installed:

- ✅ **Visual Studio 2022** (Community, Professional, or Enterprise)
- ✅ **.NET 8.0 SDK** (Download from [Microsoft .NET](https://dotnet.microsoft.com/download))
- ✅ **SQL Server** (Express, Developer, or LocalDB)
- ✅ **Git** (for cloning the repository)

## Step-by-Step Setup

### 1. Clone and Open Project

```bash
# Clone the repository
git clone <your-repository-url>
cd "no dues flow"

# Open in Visual Studio
# Double-click NoDuesSystem.sln
```

### 2. Database Setup

#### Option A: Using SQL Server Management Studio (SSMS)
1. Open SQL Server Management Studio
2. Connect to your SQL Server instance
3. Execute the following scripts in order:
   - `Database/01_CreateTables.sql`
   - `Database/02_SampleData.sql` 
   - `Database/03_StoredProcedures.sql`

#### Option B: Using Visual Studio
1. Open **View** → **SQL Server Object Explorer**
2. Connect to **(localdb)\MSSQLLocalDB**
3. Right-click **Databases** → **Add New Database** → Name: `NoDuesSystemDB`
4. Execute the SQL scripts in the Database folder

### 3. Configure Connection String

Update `appsettings.json` in the **NoDuesSystem.API** project:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NoDuesSystemDB;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

**For SQL Server Express/Developer:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=NoDuesSystemDB;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

### 4. Build and Run

1. **Set Startup Project**: Right-click `NoDuesSystem.API` → **Set as Startup Project**
2. **Build Solution**: Press `Ctrl+Shift+B` or **Build** → **Build Solution**
3. **Run Application**: Press `F5` or click **Start**

The application will open in your browser at `https://localhost:7001`

## Default Login Credentials

| Role | Email | Password |
|------|-------|----------|
| Admin | admin@company.com | Admin@123 |

## Testing the System

### 1. Login as Admin
- Navigate to `https://localhost:7001`
- Use the default admin credentials above

### 2. Create Test Users
- Go to **Admin** → **Users**
- Create employees and department approvers
- Assign appropriate roles

### 3. Submit Test Request
- Login as an employee
- Click **Submit New Request**
- Fill in the form and submit

### 4. Test Approval Workflow
- Login as a department approver
- Go to **Pending Approvals**
- Approve or reject requests

## Configuration Options

### Email Settings (Optional)
To enable email notifications, update `appsettings.json`:

```json
{
  "EmailSettings": {
    "Enabled": true,
    "SmtpServer": "smtp.gmail.com",
    "SmtpPort": 587,
    "Username": "your-email@gmail.com",
    "Password": "your-app-password",
    "FromEmail": "noreply@yourcompany.com",
    "FromName": "No Dues System"
  }
}
```

### JWT Security Settings
For production, update the JWT secret key:

```json
{
  "JwtSettings": {
    "SecretKey": "YourUniqueSecretKey_MustBe32CharactersLong!",
    "Issuer": "YourCompanyName",
    "Audience": "NoDuesSystemUsers",
    "ExpiryInHours": 24
  }
}
```

## Troubleshooting

### Common Issues

#### 1. Database Connection Error
**Error**: "Cannot open database 'NoDuesSystemDB'"
**Solution**: 
- Verify SQL Server is running
- Check connection string
- Ensure database exists

#### 2. Build Errors
**Error**: Package restore failed
**Solution**:
```bash
dotnet restore
dotnet clean
dotnet build
```

#### 3. Port Already in Use
**Error**: "Port 7001 is already in use"
**Solution**:
- Change port in `launchSettings.json`
- Or stop the conflicting application

#### 4. Authentication Issues
**Error**: "Unauthorized" responses
**Solution**:
- Check JWT settings
- Verify user roles
- Clear browser cache/localStorage

### Debug Mode
Enable detailed logging by updating `appsettings.Development.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information",
      "NoDuesSystem": "Debug"
    }
  }
}
```

## API Testing

### Using Swagger UI
1. Navigate to `https://localhost:7001/swagger`
2. Click **Authorize** button
3. Login via `/api/auth/login` endpoint
4. Copy the JWT token from response
5. Enter `Bearer <your-token>` in authorization

### Using Postman
1. Import the API collection (if available)
2. Set base URL to `https://localhost:7001`
3. Add Authorization header: `Bearer <your-jwt-token>`

## Development Tips

### Hot Reload
- Use `dotnet watch run` for automatic recompilation
- Enable hot reload in Visual Studio

### Database Changes
- Use Entity Framework migrations for schema changes
- Always backup database before major changes

### Frontend Development
- CSS/JS files are in `wwwroot` folder
- Use browser dev tools for debugging
- Bootstrap 5 classes are available

## Production Deployment

### IIS Deployment
1. Publish the application: **Build** → **Publish**
2. Copy files to IIS wwwroot
3. Configure application pool (.NET Core)
4. Update connection strings for production database

### Azure Deployment
1. Create Azure App Service
2. Configure connection strings in Azure portal
3. Deploy using Visual Studio publish profile
4. Configure custom domain and SSL

## Support

If you encounter issues:

1. **Check Logs**: Look in the `logs` folder for error details
2. **Database Issues**: Verify all SQL scripts executed successfully
3. **Email Issues**: Test SMTP settings with a simple email client
4. **Authentication**: Ensure JWT settings are correct

## Next Steps

After successful setup:

1. **Customize Departments**: Add your organization's departments
2. **User Management**: Create real user accounts
3. **Email Configuration**: Set up production email settings
4. **Branding**: Update company name and logos
5. **Backup Strategy**: Implement database backup procedures

---

**🎉 Congratulations! Your No Dues Enhancement System is ready to use.**

For detailed documentation, see the main [README.md](README.md) file.
