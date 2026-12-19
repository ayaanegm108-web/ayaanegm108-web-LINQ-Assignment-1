using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


// gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments
/*
var names = db.DepartmentList
    .Where(d => d.Code == "CS")
    .SelectMany(d => d.Courses)
    .SelectMany(c => c.Sections)
    .Where(s => s.Term.TermCode == "2026-SPRING")
    .SelectMany(s => s.Instructors)
    .Select(t => t.Instructor.User.FirstName)
    .Distinct();

foreach (var name in names)
{
    Console.WriteLine(name);
}
*/
// Q01
var today = new DateTime(2026, 3, 15);
var students = db.StudentList
    .Where(student => student.AdmissionDate.Year == 2025
    &&( student.User.LastLoginAtUtc <today.AddDays(-30)|| student.User.LastLoginAtUtc == null))
    .OrderBy(student=>student.User.LastLoginAtUtc)
    .Select(student => new { student.StudentNumber , Name = student.User.FirstName + " " + student.User.LastName , LastLogin= student.User.LastLoginAtUtc  })
    .ToList();


foreach (var student in students)
{
    Console.WriteLine($"{student.StudentNumber}: {student.Name} (Last Login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "Never"})");
}