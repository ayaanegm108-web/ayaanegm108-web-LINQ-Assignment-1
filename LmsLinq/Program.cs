using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using System.Reflection;

//Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);


//gpa > 2


// selectMany => allow projection
// source => studentProfile
// target => ernrollments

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

 //Q01
var today = new DateTime(2026, 3, 15);
var students = db.StudentList
    .Where(student => student.AdmissionDate.Year == 2025
    && (student.User.LastLoginAtUtc < today.AddDays(-30) || student.User.LastLoginAtUtc == null))
    .OrderBy(student => student.User.LastLoginAtUtc)
    .Select(student => new { student.StudentNumber, Name = student.User.FirstName + " " + student.User.LastName, LastLogin = student.User.LastLoginAtUtc })
    .ToList();

//IN another way using query syntax
var students2 = from student in db.StudentList
                where student.AdmissionDate.Year == 2025
                && (student.User.LastLoginAtUtc < today.AddDays(-30) || student.User.LastLoginAtUtc == null)
                orderby student.User.LastLoginAtUtc
                select new { student.StudentNumber, Name = student.User.FirstName + " " + student.User.LastName, LastLogin = student.User.LastLoginAtUtc };

foreach (var student in students2)
{
    Console.WriteLine($"{student.StudentNumber}: {student.Name} (Last Login: {student.LastLogin?.ToString("yyyy-MM-dd") ?? "Never"})");
}


//Q02
var courses = db.CourseList
    .Where(course => course.Code == "CS101")
    .Select(course => new
    {
        course.Code,
        Modules = course.Modules.Select(module => new { module.Title, Lessonstime = module.Lessons.Sum(lesson => lesson.EstimatedMinutes) })
    })
    .ToList();


foreach (var course in courses)
{
    Console.WriteLine($"{course.Code}: {string.Join(", ", course.Modules.Select(m => $"{m.Title} ({m.Lessonstime} mins)"))}");
}
//IN another way using query syntax
var courses2 = from course in db.CourseList
               where course.Code == "CS101"
               select new
               {
                   course.Code,
                   Modules = from module in course.Modules
                             select new { module.Title, Lessonstime = module.Lessons.Sum(lesson => lesson.EstimatedMinutes) }
               };

//Q03
var sections = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING" && section.Enrollments.Count == 0)
    .Select(section => new
    {
        section.SectionCode,
        section.Course.Title,
        section.Capacity
    });
foreach (var section in sections)
{
    Console.WriteLine($"{section.SectionCode}:    {section.Title} (Capacity: {section.Capacity})");
}

//IN another way using query syntax
var sections2 = from section in db.SectionList
                where section.Term.TermCode == "2026-SPRING" && section.Enrollments.Count == 0
                select new
                {
                    section.SectionCode,
                    section.Course.Title,
                    section.Capacity
                };

//Q04
var instructors = db.InstructorList
    .Where(instructor => instructor.Department.Code == "SE")
    .OrderBy(instructor => instructor.HireDate)
    .Select(instructor => new
                          {
                              instructor.HireDate,
                              name = instructor.User.FirstName + " " + instructor.User.LastName,
                              instructor.AcademicTitle
                          })
    .Take(5).ToList();

foreach (var instructor in instructors)
{
    Console.WriteLine($"{instructor.HireDate.ToString("yyyy-MM-dd")} {instructor.name} , {instructor.AcademicTitle}");
}
Console.WriteLine();
//IN another way using query syntax
var instructors2 = from instructor in db.InstructorList
                   where instructor.Department.Code == "SE"
                   orderby instructor.HireDate
                   select new
                   {
                       instructor.HireDate,
                       name = instructor.User.FirstName + " " + instructor.User.LastName,
                       instructor.AcademicTitle
                   };
instructors2 = instructors2.Take(5);
foreach (var instructor in instructors2)
{
    Console.WriteLine($"{instructor.HireDate.ToString("yyyy-MM-dd")} {instructor.name} , {instructor.AcademicTitle}");
}


//Q05
var studentSchedule = db.EnrollmentList
    .Where(enrollment => enrollment.Student.StudentNumber == "S202500108"
    && enrollment.Section.Term.TermCode == "2026-SPRING"
    && enrollment.EnrollmentStatus.Code == "ENROLLED")
    .SelectMany(enrollment => enrollment.Section.MeetingSlots)
    .OrderBy(slot => "SMTWRF".IndexOf(slot.DayCode))
    .ThenBy(slot => slot.StartTime);
foreach (var day in studentSchedule)
{
    Console.WriteLine($"{day.DayCode} {day.StartTime.ToString("HH:mm")}-{day.EndTime.ToString("HH:mm")}  " +
                      $"{day.Section.Course.Code} {day.Section.Course.Title}  @ {day.Section.Location}");
}
Console.WriteLine();
//IN another way using query syntax
var studentSchedule2 = from enrollment in db.EnrollmentList
                       where enrollment.Student.StudentNumber == "S202500108"
                       && enrollment.Section.Term.TermCode == "2026-SPRING"
                       && enrollment.EnrollmentStatus.Code == "ENROLLED"
                       from slot in enrollment.Section.MeetingSlots
                       orderby "SMTWRF".IndexOf(slot.DayCode), slot.StartTime
                       select slot;
foreach (var day in studentSchedule2)
{
    Console.WriteLine($"{day.DayCode} {day.StartTime.ToString("HH:mm")}-{day.EndTime.ToString("HH:mm")}  " +
                      $"{day.Section.Course.Code} {day.Section.Course.Title}  @ {day.Section.Location}");
}


//Q06
var instructorSchedule = db.SectionInstructorList
    .Where(si => si.Section.Term.TermCode == "2026-SPRING"
    && si.Instructor.EmployeeNumber == "EMP-2015-1000")
     .Select(assignment => assignment.Section)
     .Select(section => new
     {
         section.SectionCode,
         section.Capacity,
         Enrolled = section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),
         Waitlist = section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
     })
      .Select(row => new
      {
          row.SectionCode,
          row.Capacity,
          row.Enrolled,
          row.Waitlist,
          FillPercent = (int)Math.Round(row.Enrolled * 100.0 / row.Capacity)
      })
    .OrderByDescending(row => row.FillPercent);
foreach (var row in instructorSchedule)
{
    Console.WriteLine($"{row.SectionCode}  {row.Enrolled}/{row.Capacity} ({row.FillPercent}%)  waitlist {row.Waitlist}");
}
//IN another way using query syntax
Console.WriteLine();
var instructorSchedule2 = from si in db.SectionInstructorList
                          where si.Section.Term.TermCode == "2026-SPRING"
                          && si.Instructor.EmployeeNumber == "EMP-2015-1000"
                          let section = si.Section
                          let enrolledCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED")
                          let waitlistCount = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")
                          let fillPercent = (int)Math.Round(enrolledCount * 100.0 / section.Capacity)
                          orderby fillPercent descending
                          select new
                          {
                              section.SectionCode,
                              section.Capacity,
                              Enrolled = enrolledCount,
                              Waitlist = waitlistCount,
                              FillPercent = fillPercent
                          };
foreach (var row in instructorSchedule2)

{
    Console.WriteLine($"{row.SectionCode}  {row.Enrolled}/{row.Capacity} ({row.FillPercent}%)  waitlist {row.Waitlist}");
}

//Q07
var result = db.PaymentList
    .Select(payment => new
    {
        payment.PaymentMethod.Name,
        Total = payment.PaymentMethod.Payments.Sum(p => p.Amount),
        Largest = payment.PaymentMethod.Payments.Any()
            ? payment.PaymentMethod.Payments.Max(p => p.Amount) : 0m
    }).Distinct().OrderByDescending(row => row.Total);

foreach (var row in result)
{
    Console.WriteLine($"{row.Name}  {row.Total:N0} EGP  largest {row.Largest:N0}");
}

//IN another way using query syntax
Console.WriteLine();
var result2 = from payment in db.PaymentList
              let method = payment.PaymentMethod
              group payment by method into g
              select new
              {
                  g.Key.Name,
                  Total = g.Sum(p => p.Amount),
                  Largest = g.Any() ? g.Max(p => p.Amount) : 0m
              } into row
              orderby row.Total descending
              select row;
foreach (var row in result2)
{
    Console.WriteLine($"{row.Name}  {row.Total:N0} EGP  largest {row.Largest:N0}");
}

//Q08
var currentTermId = db.AcademicTermList.Max(term => term.Id);
var instructor_With_NO_Sections = db.InstructorList
    .Where(instructor => !instructor.SectionAssignments
        .Any(assignment => assignment.Section.TermId == currentTermId))
    .Select(instructor => new
    {
        DepartmentCode = instructor.Department.Code,
        Name = instructor.User.FirstName + " " + instructor.User.LastName,
        instructor.AcademicTitle
    })
    .OrderBy(instructor => instructor.Name);

foreach (var instructor in instructor_With_NO_Sections)
{
    Console.WriteLine($"{instructor.DepartmentCode}  {instructor.Name} ({instructor.AcademicTitle})");

}

//IN another way using query syntax
Console.WriteLine();
var instructor_With_NO_Sections2 = from instructor in db.InstructorList
                                   where !instructor.SectionAssignments
                                       .Any(assignment => assignment.Section.TermId == currentTermId)
                                   orderby instructor.User.FirstName, instructor.User.LastName
                                   select new
                                   {
                                       DepartmentCode = instructor.Department.Code,
                                       Name = instructor.User.FirstName + " " + instructor.User.LastName,
                                       instructor.AcademicTitle
                                   };
foreach (var instructor in instructor_With_NO_Sections2)
{
    Console.WriteLine($"{instructor.DepartmentCode}  {instructor.Name} ({instructor.AcademicTitle})");
}

// Q09
var searchText = "data";

var mixedResults = db.CourseList
    .Where(course => course.Title.ToLower().Contains(searchText))
    .Cast<object>()
    .Concat(db.ProgramList.Where(program => program.Name.ToLower().Contains(searchText)))
    .Concat(db.DepartmentList.Where(department => department.Name.ToLower().Contains(searchText)))
    .ToList();

var coursesTab = mixedResults.OfType<Course>().ToList();

Console.WriteLine($"{mixedResults.Count} results; Courses tab:");
foreach (var course in coursesTab)
{
    Console.WriteLine($"{course.Code} {course.Title}");
}

//IN another way using query syntax
Console.WriteLine();
var mixedResults2 = (from course in db.CourseList
                     where course.Title.ToLower().Contains(searchText)
                     select (object)course)
                    .Concat(from program2 in db.ProgramList
                            where program2.Name.ToLower().Contains(searchText)
                            select (object)program2)
                    .Concat(from department in db.DepartmentList
                            where department.Name.ToLower().Contains(searchText)
                            select (object)department)
                    .ToList();
foreach (var course in mixedResults2.OfType<Course>())
{
    Console.WriteLine($"{course.Code} {course.Title}");
}

//Q10
var promotions = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .Select(section => new
                       {
                           section.SectionCode,
                           section.Capacity,
                           Enrolled = section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),
                           Next = section.Enrollments
            .Where(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST"
                              && enrollment.WaitlistPosition != null)
            .OrderBy(enrollment => enrollment.WaitlistPosition)
            .FirstOrDefault()
                       })
    .Where(row => row.Enrolled < row.Capacity && row.Next != null);
foreach (var row in promotions)
{
    Console.WriteLine($"{row.SectionCode}   promote: {row.Next.Student.StudentNumber}  (waitlist #{row.Next.WaitlistPosition})");
}

//Q12
var invoiceNumber = "INV-2026-SPRING-S202100014";

var lines = db.InvoiceItemList
    .Where(invoiceItem => invoiceItem.Invoice.InvoiceNumber == invoiceNumber)
    .Select(invoiceItem => new
    {
        invoiceItem.Description,
        invoiceItem.LineAmount
    })
    .ToList();

foreach (var line in lines)
{
    Console.WriteLine($"{line.Description,-35}{line.LineAmount,8}");
}

var total = lines.Sum(line => line.LineAmount);
var paid = db.PaymentList
    .Where(payment => payment.Invoice.InvoiceNumber == invoiceNumber)
    .Sum(payment => payment.Amount);

Console.WriteLine($"Total {total}  Paid {paid}  Remaining {total - paid}");

// Q13

var unpaidEmails = db.InvoiceList
    .Where(invoice => invoice.TotalAmount > invoice.PaidAmount)
    .Select(invoice => invoice.Student.User.Email)
    .Distinct()
    .OrderBy(email => email)
    .ToList();
foreach (var batch in unpaidEmails.Chunk(100))
{
    Console.WriteLine($"batch of {batch.Length}: {batch.First()} .. {batch.Last()}");
}

//Q14 => need to focus on this one
var currentStudent = db.StudentList.First(student => student.StudentNumber == "S202400059");
var program = currentStudent.Memberships.First(membership => membership.IsActive).Program;

var passedCourseIds = currentStudent.Enrollments
    .Where(enrollment => enrollment.FinalScore >= enrollment.Section.Course.PassingScore)
    .Select(enrollment => enrollment.Section.CourseId)
    .Distinct()
    .ToList();

var availableCourses = program.ProgramCourses
    .Select(programCourse => programCourse.Course)
    .Where(course => course.IsActive
        && !passedCourseIds.Contains(course.Id)
        && course.Prerequisites.All(prerequisite => currentStudent.Enrollments.Any(enrollment =>
            enrollment.Section.CourseId == prerequisite.PrerequisiteCourseId
            && enrollment.FinalScore >= prerequisite.MinimumGradePercent)))
    .OrderBy(course => course.Code)
    .Select(course => course.Code)
    .ToList();

Console.WriteLine($"{program.Code}, passed {passedCourseIds.Count} courses");
Console.WriteLine(string.Join(", ", availableCourses));


//Q15 => did not match the number of rows in the sample output=> got an issue here 
var probationCourses = db.StudentList
    .Where(student => student.CurrentGpa < 2.0m)
    .SelectMany(student => student.Enrollments
        .Where(enrollment => enrollment.Section.Term.TermCode == "2026-SPRING"
            && enrollment.AttendanceRecords.Any(record => record.AttendanceStatus.Code == "ABSENT"))
        .Select(enrollment => new
                              {
                                  student.StudentNumber,
                                  student.CurrentGpa,
                                  enrollment.Section.Course.Code
                              }));

foreach (var row in probationCourses)
{
    Console.WriteLine($"{row.StudentNumber} {row.CurrentGpa:F2}  {row.Code}");
}
//Q16
var commited_stugents = db.EnrollmentList
    .Where(enrollment => enrollment.Section.Term.TermCode == "2025-SPRING"
            && enrollment.AttendanceRecords.Any()
            && enrollment.AttendanceRecords.Count == enrollment.Section.AttendanceSessions.Count
            && enrollment.AttendanceRecords.All(record => record.AttendanceStatus.CountsAsPresent
                                                      && record.MinutesLate == 0)
    ).Select(enrollment => new
    {
        enrollment.Student.StudentNumber,
        enrollment.Section.Course.Code,
        enrollment.Section.AttendanceSessions.Count
    }).ToList();
foreach (var row in commited_stugents)
{
    Console.WriteLine($"{row.StudentNumber}  {row.Code}  {row.Count}");
}

//Q17
var students_At_Risk = db.InvoiceList
    .Where(Invoice => Invoice.Student.CurrentGpa < 2.0m
    && Invoice.TotalAmount > Invoice.PaidAmount)
    .Select(Invoice => new
    {
        Invoice.Student.StudentNumber,
        Invoice.Student.CurrentGpa,
        Remaining = (Invoice.TotalAmount - Invoice.PaidAmount)
    }).OrderBy(student => student.CurrentGpa)
    .ThenByDescending(student => student.Remaining)
    .GroupBy(student => new { student.StudentNumber, student.CurrentGpa })
    .ToList();
foreach (var row in students_At_Risk)
{
    Console.WriteLine($"{row.Key.StudentNumber}    GPA  {row.Key.CurrentGpa:F2}  owes {row.First().Remaining:N0}");
}

//Q18
var hardest_Courses = db.EnrollmentList
    .Where(Enrollment => Enrollment.Section.Term.TermCode == "2025-SPRING")
    .GroupBy(Enrollment => Enrollment.Section.Course.Code)
    .Select(courseGroup => new
    {
        minScore = courseGroup.Min(c => c.FinalScore),
        maxScore = courseGroup.Max(c => c.FinalScore),
        avgScore = courseGroup.Average(C => C.FinalScore),
        Code = courseGroup.Key
    }).OrderBy(course => course.avgScore)
    .Take(5);

foreach (var row in hardest_Courses)
{
    Console.WriteLine($"{row.Code} avg {row.avgScore:F2} min {row.minScore:F2}  max {row.maxScore:F2}  ");
}

//Q19
var lastTerm = db.AcademicTermList.OrderByDescending(term => term.TermCode).Skip(1).FirstOrDefault();
var studentCourses = db.EnrollmentList
    .Where(enrollment => enrollment.Student.StudentNumber == "S202300178"
     && enrollment.EnrollmentStatus.Code == "COMPLETED"
     && enrollment.FinalGrade != null)
    .OrderBy(enrollment => enrollment.Section.Term.StartDate)
    .ThenBy(enrollment => enrollment.Section.Course.Code)
    .Select(enrollment => new
    {
        enrollment.Section.Term.TermCode,
        enrollment.Section.Course.Code,
        enrollment.FinalGrade,
        enrollment.Section.Course.CreditHours
    })
    .ToList();

foreach (var row in studentCourses)
{
    Console.WriteLine($"{row.TermCode:F2}  {row.Code:F2}  {row.FinalGrade:F2}    {row.CreditHours}h");
}

//Q20 => red flag
var coursesNeedingSection = db.SectionList
    .Where(section => section.Term.TermCode == "2026-SPRING")
    .GroupBy(section => section.Course.Code)
    .Where(courseGroup =>
        courseGroup.All(section => section.Enrollments
            .Count(enrollment => enrollment.EnrollmentStatus.CountsTowardCapacity) * 100 >= section.Capacity * 80)
        && courseGroup.Any(section => section.Enrollments
            .Any(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST")))
    .Select(courseGroup => new { Code = courseGroup.Key, SectionCount = courseGroup.Count() });

foreach (var course in coursesNeedingSection)
    Console.WriteLine($"{course.Code}: {course.SectionCount} sections");