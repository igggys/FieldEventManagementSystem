namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Logging;

    public class EmployeesService(
        Repository repository,
        Hasher hasher,
        IDeskPublisher desk,
        IDeskMembership membership,
        ILogger<EmployeesService> logger)
    {
        public async Task<IReadOnlyList<EmployeeAdminResponse>> ListAsync(CancellationToken cancellationToken)
        {
            var employees = await repository.ListEmployeesAsync(cancellationToken);
            return employees.Select(ToResponse).ToList();
        }

        public async Task<EmployeeAdminResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken)
        {
            var name = RequireText(request.Name, 200, "Name is required.");
            var email = RequireEmail(request.Email);
            var phone = RequireText(request.PhoneNumber, 32, "Phone number is required.");
            var type = RequireType(request.EmployeeType);
            var password = RequirePassword(request.Password);

            if (await repository.FindEmployeeByEmailAsync(email, cancellationToken) is not null)
                throw new DeskException(StatusCodes.Status409Conflict, "An employee with this email already exists.");

            var employee = new Employee
            {
                Id = Guid.NewGuid(),
                Name = name,
                Email = email,
                PhoneNumber = phone,
                EmployeeType = type,
                EmployeeStatus = EmployeeStatus.Offline,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };
            hasher.HashPassword(employee, password);
            repository.AddEmployee(employee);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Employee {EmployeeId} ({Email}) created as {Type}.", employee.Id, employee.Email, employee.EmployeeType);
            await desk.PublishAsync("staff");
            return ToResponse(employee);
        }

        public async Task<EmployeeAdminResponse> UpdateAsync(Guid employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken)
        {
            var employee = await LoadAsync(employeeId, cancellationToken);
            var name = RequireText(request.Name, 200, "Name is required.");
            var email = RequireEmail(request.Email);
            var phone = RequireText(request.PhoneNumber, 32, "Phone number is required.");
            var type = RequireType(request.EmployeeType);

            var other = await repository.FindEmployeeByEmailAsync(email, cancellationToken);
            if (other is not null && other.Id != employee.Id)
                throw new DeskException(StatusCodes.Status409Conflict, "An employee with this email already exists.");

            await EnsureLastManagerAsync(employee, type, request.IsActive, cancellationToken);

            var previousType = employee.EmployeeType;
            var previousActive = employee.IsActive;
            employee.Name = name;
            employee.Email = email;
            employee.PhoneNumber = phone;
            employee.EmployeeType = type;
            employee.IsActive = request.IsActive;
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Employee {EmployeeId} updated.", employee.Id);
            if (previousType != type || previousActive != request.IsActive)
                await membership.SyncAsync(employee.Id, previousType, type, request.IsActive);
            await desk.PublishAsync("staff");
            return ToResponse(employee);
        }

        public async Task SetPasswordAsync(Guid employeeId, ChangeEmployeePasswordRequest request, CancellationToken cancellationToken)
        {
            var employee = await LoadAsync(employeeId, cancellationToken);
            var password = RequirePassword(request.Password);
            hasher.HashPassword(employee, password);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Employee {EmployeeId} password changed.", employee.Id);
        }

        private async Task<Employee> LoadAsync(Guid employeeId, CancellationToken cancellationToken)
        {
            return await repository.FindEmployeeByIdAsync(employeeId, cancellationToken)
                ?? throw new DeskException(StatusCodes.Status404NotFound, "Employee was not found.");
        }

        private async Task EnsureLastManagerAsync(
            Employee employee,
            EmployeeType nextType,
            bool nextActive,
            CancellationToken cancellationToken)
        {
            var staysManager = employee.EmployeeType == EmployeeType.Manager && employee.IsActive;
            var willBeManager = nextType == EmployeeType.Manager && nextActive;
            if (!staysManager || willBeManager)
                return;

            if (await repository.CountActiveManagersAsync(cancellationToken) <= 1)
                throw new DeskException(StatusCodes.Status409Conflict, "The last active manager cannot be removed.");
        }

        private static EmployeeAdminResponse ToResponse(Employee employee)
        {
            return new EmployeeAdminResponse
            {
                Id = employee.Id,
                Name = employee.Name,
                Email = employee.Email,
                PhoneNumber = employee.PhoneNumber,
                EmployeeType = employee.EmployeeType,
                EmployeeStatus = employee.EmployeeStatus,
                IsActive = employee.IsActive,
                CreatedAt = employee.CreatedAt
            };
        }

        private static EmployeeType RequireType(EmployeeType type)
        {
            if (type is not (EmployeeType.Manager or EmployeeType.FieldOperator))
                throw new DeskException(StatusCodes.Status400BadRequest, "Employee type is invalid.");
            return type;
        }

        private static string RequirePassword(string? password)
        {
            if (string.IsNullOrWhiteSpace(password))
                throw new DeskException(StatusCodes.Status400BadRequest, "Password is required.");
            return password;
        }

        private static string RequireEmail(string? email)
        {
            var value = RequireText(email, 256, "Email is required.");
            return value;
        }

        private static string RequireText(string? value, int maxLength, string requiredMessage)
        {
            var text = (value ?? string.Empty).Trim();
            if (text.Length == 0)
                throw new DeskException(StatusCodes.Status400BadRequest, requiredMessage);
            return text.Length <= maxLength ? text : text[..maxLength];
        }
    }
}
