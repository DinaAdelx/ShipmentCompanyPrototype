using Microsoft.EntityFrameworkCore;
using ShipmentERP.Application.Common;
using ShipmentERP.Domain.Entities;
using ShipmentERP.Domain.Enums;

namespace ShipmentERP.Application.HR;

public record CreateEmployeeRequest(string FullName, string Email, string Phone, string JobTitle, int DepartmentId, decimal BaseSalary, bool IsDriver, string? LicenseNumber, string? VehicleType, string? VehiclePlate);

public class HrService
{
    private readonly IApplicationDbContext _db;
    private readonly ICurrentUserService _currentUser;
    private readonly AuditAndNotificationService _audit;

    public HrService(IApplicationDbContext db, ICurrentUserService currentUser, AuditAndNotificationService audit)
    {
        _db = db;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<object> GetEmployeesAsync(CancellationToken ct = default) =>
        await _db.Employees.Include(e => e.Department).Include(e => e.DriverProfile)
            .Select(e => new
            {
                e.Id,
                e.EmployeeCode,
                e.FullName,
                e.Email,
                e.Phone,
                e.JobTitle,
                Department = e.Department.Name,
                e.HireDate,
                e.BaseSalary,
                e.AttendanceDaysThisMonth,
                e.IsActive,
                IsDriver = e.DriverProfile != null,
                DriverStatus = e.DriverProfile != null ? e.DriverProfile.Status.ToString() : null
            }).ToListAsync(ct);

    public async Task<object> GetDriversAsync(CancellationToken ct = default) =>
        await _db.Drivers.Include(d => d.Employee)
            .Select(d => new
            {
                d.Id,
                d.EmployeeId,
                FullName = d.Employee.FullName,
                d.Employee.Phone,
                d.LicenseNumber,
                d.VehicleType,
                d.VehiclePlate,
                Status = d.Status.ToString()
            }).ToListAsync(ct);

    public async Task<Employee> CreateEmployeeAsync(CreateEmployeeRequest req, CancellationToken ct = default)
    {
        var count = await _db.Employees.CountAsync(ct) + 1;
        var emp = new Employee
        {
            EmployeeCode = $"EMP-{count:D3}",
            FullName = req.FullName,
            Email = req.Email,
            Phone = req.Phone,
            JobTitle = req.JobTitle,
            DepartmentId = req.DepartmentId,
            HireDate = DateTime.UtcNow,
            BaseSalary = req.BaseSalary,
            CreatedBy = _currentUser.Username
        };

        if (req.IsDriver)
        {
            emp.DriverProfile = new Driver
            {
                LicenseNumber = req.LicenseNumber ?? $"CDL-{count:D5}",
                VehicleType = req.VehicleType ?? "Box Truck",
                VehiclePlate = req.VehiclePlate ?? $"TRK-{count:D3}",
                Status = DriverStatus.Available,
                CreatedBy = _currentUser.Username
            };
        }

        _db.Employees.Add(emp);
        _audit.AddAudit("CreateEmployee", "Employee", emp.EmployeeCode, $"Added employee {req.FullName} ({req.JobTitle})");
        await _db.SaveChangesAsync(ct);
        return emp;
    }
}
