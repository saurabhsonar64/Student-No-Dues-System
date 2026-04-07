# No Dues Enhancement System

A comprehensive ASP.NET Core web application for managing employee no dues requests with dynamic department approvals, role-based authentication, and automated workflow management.

## 🚀 Features

### Core Functionality
- **Dynamic No Dues Requests**: Employees can submit requests with configurable department approvals
- **Multi-Department Workflow**: Each department can independently approve/reject requests
- **Real-time Progress Tracking**: Visual progress indicators and status updates
- **Role-Based Access Control**: Admin, Employee, Department Approver, HR, and SuperAdmin roles

### Advanced Features
- **Email Notifications**: Automated email alerts for request submissions and status changes
- **Audit Trail**: Complete logging of all system activities
- **Dashboard Analytics**: Comprehensive statistics and reporting
- **Responsive UI**: Modern, mobile-friendly interface with Bootstrap 5
- **RESTful API**: Complete API endpoints for all operations

### Security & Compliance
- **JWT Authentication**: Secure token-based authentication
- **Role-Based Authorization**: Granular permission control
- **Data Validation**: Comprehensive input validation and sanitization
- **Audit Logging**: Complete activity tracking for compliance

## 🏗️ Architecture

### Technology Stack
- **Backend**: ASP.NET Core 8.0, Entity Framework Core
- **Database**: SQL Server with comprehensive schema
- **Frontend**: Razor Pages, Bootstrap 5, jQuery, DataTables
- **Authentication**: ASP.NET Core Identity with JWT
- **Email**: MailKit for SMTP email delivery
- **Logging**: Serilog for structured logging

### Project Structure
```
NoDuesSystem/
├── NoDuesSystem.API/          # Web API and Razor Pages
├── NoDuesSystem.Core/         # Domain entities and DTOs
├── NoDuesSystem.Infrastructure/ # Data access and services
└── Database/                  # SQL scripts and schema
```

## 📋 Prerequisites

- .NET 8.0 SDK
- SQL Server 2019+ or SQL Server LocalDB
- Visual Studio 2022 or VS Code
- IIS Express (for development)

## 🛠️ Installation & Setup

### 1. Clone the Repository
```bash
git clone <repository-url>
cd no-dues-system
```

### 2. Database Setup
```bash
# Navigate to database folder
cd Database

# Execute SQL scripts in order:
# 1. Run 01_CreateTables.sql to create the database schema
# 2. Run 02_SampleData.sql to insert sample data
# 3. Run 03_StoredProcedures.sql to create stored procedures
```

### 3. Configuration
Update `appsettings.json` in the API project:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=NoDuesSystemDB;Trusted_Connection=true;MultipleActiveResultSets=true"
  },
  "JwtSettings": {
    "SecretKey": "YourSecretKeyHere_MustBe32CharactersLong!",
    "Issuer": "NoDuesSystem",
    "Audience": "NoDuesSystemUsers",
    "ExpiryInHours": 24
  },
  "EmailSettings": {
    "Enabled": true,
    "SmtpServer": "your-smtp-server.com",
    "SmtpPort": 587,
    "Username": "your-email@company.com",
    "Password": "your-password",
    "FromEmail": "noreply@company.com",
    "FromName": "No Dues System"
  }
}
```

### 4. Build and Run
```bash
# Restore packages
dotnet restore

# Build solution
dotnet build

# Run the application
cd NoDuesSystem.API
dotnet run
```

The application will be available at:
- **Web Interface**: https://localhost:7001
- **API Documentation**: https://localhost:7001/swagger

## 👥 Default Users

The system creates default users during startup:

| Role | Email | Password | Description |
|------|-------|----------|-------------|
| SuperAdmin | admin@company.com | Admin@123 | System administrator |

Additional users can be created through the registration API or admin interface.

## 📚 API Documentation

### Authentication Endpoints
- `POST /api/auth/login` - User login
- `POST /api/auth/register` - User registration
- `POST /api/auth/change-password` - Change password
- `GET /api/auth/profile` - Get user profile

### No Dues Request Endpoints
- `POST /api/nodues/requests` - Create new request
- `GET /api/nodues/requests/{id}` - Get request details
- `GET /api/nodues/my-requests` - Get user's requests
- `PUT /api/nodues/requests/{id}/approvals/{deptId}` - Update approval status
- `GET /api/nodues/pending-approvals` - Get pending approvals
- `GET /api/nodues/dashboard/stats` - Get dashboard statistics

### Department Management
- `GET /api/department` - Get all departments
- `POST /api/department` - Create department
- `PUT /api/department/{id}` - Update department
- `DELETE /api/department/{id}` - Delete department

### Notifications
- `GET /api/notification` - Get user notifications
- `PUT /api/notification/{id}/mark-read` - Mark notification as read
- `GET /api/notification/unread-count` - Get unread count

## 🔧 Configuration Options

### System Settings
The system supports dynamic configuration through the SystemSettings table:

| Setting Key | Description | Default Value |
|-------------|-------------|---------------|
| EmailEnabled | Enable/disable email notifications | true |
| MaxRequestsPerEmployee | Maximum active requests per employee | 5 |
| AutoApprovalDays | Days for escalation | 7 |
| CompanyName | Company name for emails | ABC Corporation |
| RequestNumberPrefix | Prefix for request numbers | ND |

### Department Configuration
- **Dynamic Departments**: Add/remove departments without code changes
- **Approval Hierarchy**: Configure department order and requirements
- **Approver Assignment**: Assign specific users as department approvers

## 🎯 Usage Guide

### For Employees
1. **Submit Request**: Navigate to "Submit New Request" and fill in details
2. **Track Progress**: View request status and department-wise approvals
3. **Receive Notifications**: Get email and in-app notifications for updates

### For Department Approvers
1. **Review Requests**: Access "Pending Approvals" to see requests requiring action
2. **Approve/Reject**: Review request details and provide approval decision
3. **Add Remarks**: Include comments or conditions with approval decisions

### For Administrators
1. **Manage Departments**: Add, modify, or deactivate departments
2. **User Management**: Assign roles and manage user permissions
3. **System Monitoring**: View audit trails and system statistics

## 🔒 Security Features

### Authentication & Authorization
- JWT token-based authentication
- Role-based access control (RBAC)
- Password complexity requirements
- Account lockout protection

### Data Protection
- Input validation and sanitization
- SQL injection prevention
- XSS protection
- CSRF protection

### Audit & Compliance
- Complete audit trail logging
- User activity tracking
- Data change history
- Compliance reporting

## 📊 Monitoring & Logging

### Structured Logging
- Serilog integration with file and console outputs
- Configurable log levels
- Request/response logging
- Error tracking and alerting

### Performance Monitoring
- Database query optimization
- Response time tracking
- Resource usage monitoring
- Background job processing

## 🚀 Deployment

### Production Deployment
1. **Database**: Deploy to production SQL Server
2. **Application**: Deploy to IIS or Azure App Service
3. **Configuration**: Update connection strings and settings
4. **SSL**: Configure HTTPS certificates
5. **Monitoring**: Set up application insights and logging

### Docker Deployment (Optional)
```dockerfile
# Example Dockerfile structure
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["NoDuesSystem.API/NoDuesSystem.API.csproj", "NoDuesSystem.API/"]
RUN dotnet restore "NoDuesSystem.API/NoDuesSystem.API.csproj"
COPY . .
WORKDIR "/src/NoDuesSystem.API"
RUN dotnet build "NoDuesSystem.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NoDuesSystem.API.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "NoDuesSystem.API.dll"]
```

## 🔧 Troubleshooting

### Common Issues
1. **Database Connection**: Verify connection string and SQL Server availability
2. **Email Not Sending**: Check SMTP settings and credentials
3. **Authentication Issues**: Verify JWT settings and token expiration
4. **Permission Errors**: Check user roles and authorization policies

### Debug Mode
Enable detailed logging in `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "Microsoft.AspNetCore": "Information"
    }
  }
}
```

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## 📄 License

This project is licensed under the MIT License - see the LICENSE file for details.

## 📞 Support

For support and questions:
- Create an issue in the repository
- Contact the development team
- Check the documentation and FAQ

## 🔄 Version History

### v1.0.0 (Current)
- Initial release with core functionality
- Dynamic department management
- Role-based authentication
- Email notifications
- Audit trail logging
- Responsive web interface

### Planned Features
- Mobile application
- Advanced reporting and analytics
- Integration with HR systems
- Workflow automation enhancements
- Multi-language support

---

**Built with ❤️ using ASP.NET Core and modern web technologies**
