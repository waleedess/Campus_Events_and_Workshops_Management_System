// Member 1
using CampusEvents.Models;

namespace CampusEvents.Data;

// Invented people and events for development and demonstrations. Dates are set
// relative to the day the database is first filled, so there are always past,
// current and upcoming events.
public static class SampleData
{
    public static readonly (string Email, string Name)[] Organizers =
    [
        ("organizer1@campus.example", "Salma Nabil"),
        ("organizer2@campus.example", "Karim Adel"),
        ("organizer3@campus.example", "Hana Mostafa")
    ];

    public static readonly (string Email, string Name)[] Students =
    [
        ("student1@campus.example", "Omar Hassan"),
        ("student2@campus.example", "Nour Ibrahim"),
        ("student3@campus.example", "Youssef Samir"),
        ("student4@campus.example", "Mariam Tarek"),
        ("student5@campus.example", "Ali Mahmoud"),
        ("student6@campus.example", "Farida Khaled"),
        ("student7@campus.example", "Mina Girgis"),
        ("student8@campus.example", "Laila Fathy"),
        ("student9@campus.example", "Ahmed Sherif"),
        ("student10@campus.example", "Jana Wael"),
        ("student11@campus.example", "Ziad Hany"),
        ("student12@campus.example", "Malak Essam")
    ];

    // Member 1
    // Day: days from today. Closes: days before the event that registration ends.
    // Taken: confirmed registrations, at most one per sample student.
    private record Sample(
        string Title, string Category, string Venue, int Day, int Hour, int Hours,
        int Capacity, int Taken, int Closes, string Description,
        string? Requirements = null, EventStatus Status = EventStatus.Published);

    private static readonly (string Name, string Description)[] Categories =
    [
        ("Technology", "Programming, electronics and digital tools."),
        ("Careers", "Job search, interviews and professional skills."),
        ("Academic Skills", "Study methods, writing and research."),
        ("Arts and Culture", "Music, film, photography and design."),
        ("Sports", "Tournaments, training and outdoor activities."),
        ("Community", "Volunteering and student life.")
    ];

    // Member 1
    private static readonly Sample[] Samples =
    [
        // Past, attendance recorded
        new("Introduction to Git and GitHub", "Technology", "Computer Lab 2", -21, 14, 3, 30, 11, 2,
            "Learn to track changes, work on branches and share code with a team.", "Bring a laptop with Git installed."),
        new("CV Writing Clinic", "Careers", "Career Centre", -14, 11, 2, 20, 9, 1,
            "Get your CV reviewed line by line and leave with a stronger version.", "Bring a printed copy of your CV."),
        new("Campus Chess Tournament", "Sports", "Student Union Hall", -9, 10, 6, 16, 12, 3,
            "Five rounds, open to all levels. Boards and clocks are provided."),
        new("Public Speaking Basics", "Academic Skills", "Room B12", -5, 13, 2, 15, 8, 1,
            "Practise opening strongly, handling nerves and answering questions."),

        // Past, attendance not recorded yet
        new("Campus Photography Walk", "Arts and Culture", "Main Gate", -2, 16, 2, 12, 7, 1,
            "Walk the campus with other photographers and compare your shots at the end.", "Any camera, including a phone."),

        // Upcoming, registration already closed
        new("Study Skills for Final Exams", "Academic Skills", "Lecture Hall 3", 1, 12, 2, 40, 10, 2,
            "Plan your revision, choose what to study first and use past papers well."),

        // Upcoming and full
        new("Arduino for Beginners", "Technology", "Electronics Lab", 6, 14, 3, 8, 8, 2,
            "Wire a sensor, write your first sketch and make an LED react to light.", "No experience needed. Kits are provided."),
        new("3D Printing Workshop", "Technology", "Maker Space", 13, 13, 3, 10, 10, 3,
            "Prepare a model for printing and see how the settings change the result.", "Install the slicer software before you come."),

        // Upcoming, one seat left
        new("Robotics Lab Tour", "Technology", "Engineering Building, Floor 2", 8, 11, 1, 12, 11, 1,
            "See the student robots up close and talk to the team that builds them."),

        // Upcoming and open
        new("Mock Interview Day", "Careers", "Career Centre", 5, 10, 5, 24, 9, 1,
            "Two short practice interviews, each followed by direct feedback.", "Choose the job advert you want to practise for."),
        new("Web Development with Razor Pages", "Technology", "Computer Lab 1", 9, 15, 3, 25, 10, 2,
            "Build a small site with forms, validation and a database.", "Basic C# knowledge."),
        new("Research Paper Reading Group", "Academic Skills", "Library Room 4", 7, 17, 1, 15, 4, 1,
            "Read one paper together and discuss its method and results.", "Read the paper before the session."),
        new("Five-a-Side Football Cup", "Sports", "Sports Field", 12, 16, 4, 60, 12, 3,
            "Register on your own and you will be placed in a team."),
        new("Watercolour for Beginners", "Arts and Culture", "Art Studio", 11, 14, 2, 14, 6, 2,
            "Learn washes, layering and simple colour mixing. Paint and paper are provided."),
        new("Community Garden Morning", "Community", "Behind the Library", 4, 9, 3, 30, 5, 1,
            "Help prepare the beds for planting and take some herbs home.", "Wear closed shoes."),
        new("Data Analysis with Excel", "Technology", "Computer Lab 2", 16, 13, 3, 30, 7, 2,
            "Clean a messy data set, summarise it with pivot tables and chart the result."),
        new("Finding Your First Internship", "Careers", "Lecture Hall 1", 18, 12, 2, 80, 11, 1,
            "Where to look, when to apply and what employers ask first-time applicants."),
        new("Table Tennis Open", "Sports", "Sports Hall", 20, 15, 4, 32, 3, 2,
            "Singles knockout for all levels.", "Bring indoor shoes."),
        new("Used Book Exchange", "Community", "Student Union Hall", 22, 11, 4, 100, 2, 1,
            "Swap textbooks and novels with other students. Leftover books go to the library."),
        new("Academic Writing Workshop", "Academic Skills", "Room B12", 24, 14, 2, 20, 0, 2,
            "Structure an argument, cite sources correctly and edit your own draft.", "Bring one page of your own writing."),
        new("Acoustic Music Evening", "Arts and Culture", "Open-Air Theatre", 27, 19, 3, 120, 8, 1,
            "Student bands and solo acts. Register to reserve a seat in the audience."),

        // Cancelled
        new("Open-Air Film Night", "Arts and Culture", "Open-Air Theatre", 10, 19, 3, 90, 5, 1,
            "A classic film on the big screen, chosen by student vote.", Status: EventStatus.Cancelled),
        new("Beginner Rowing Session", "Sports", "River Club", 15, 8, 2, 10, 0, 3,
            "A first lesson on the water with a qualified coach.", "You must be able to swim.", EventStatus.Cancelled),

        // Drafts, visible only to their organizer and administrators
        new("Introduction to Cyber Security", "Technology", "Computer Lab 1", 30, 14, 2, 30, 0, 2,
            "Common attacks, strong passwords and safe habits online.", Status: EventStatus.Draft),
        new("Peer Tutor Training", "Community", "Library Room 4", 33, 10, 3, 18, 0, 2,
            "Learn to run a tutoring session and support other students.", Status: EventStatus.Draft)
    ];

    // Member 1
    public static List<Event> CreateEvents(
        IReadOnlyList<ApplicationUser> organizers, IReadOnlyList<ApplicationUser> students, DateTime now)
    {
        var categories = Categories.ToDictionary(
            c => c.Name, c => new Category { Name = c.Name, Description = c.Description });

        var events = new List<Event>();
        for (var i = 0; i < Samples.Length; i++)
        {
            var sample = Samples[i];
            var start = now.Date.AddDays(sample.Day).AddHours(sample.Hour);
            var item = new Event
            {
                Title = sample.Title,
                Description = sample.Description,
                Requirements = sample.Requirements,
                Venue = sample.Venue,
                StartDate = start,
                EndDate = start.AddHours(sample.Hours),
                RegistrationDeadline = start.AddDays(-sample.Closes),
                Capacity = sample.Capacity,
                ConfirmedCount = sample.Taken,
                Status = sample.Status,
                Category = categories[sample.Category],
                Organizer = organizers[i % organizers.Count]
            };

            AddRegistrations(item, i, students, now);
            events.Add(item);
        }

        return events;
    }

    // Member 1
    private static void AddRegistrations(
        Event item, int eventIndex, IReadOnlyList<ApplicationUser> students, DateTime now)
    {
        var lastDay = item.RegistrationDeadline < now ? item.RegistrationDeadline : now;

        // Every fourth event with registrations also gets a cancelled one.
        var addCancelled = eventIndex % 4 == 0
            && item.ConfirmedCount > 0
            && item.ConfirmedCount < students.Count;
        var total = item.ConfirmedCount + (addCancelled ? 1 : 0);

        for (var n = 0; n < total; n++)
        {
            var registration = new EventRegistration
            {
                // A different starting student for each event spreads them out.
                Student = students[(eventIndex * 5 + n) % students.Count],
                RegistrationDate = lastDay.AddDays(-1 - n % 6).AddMinutes(-17 * n),
                Status = n < item.ConfirmedCount
                    ? RegistrationStatus.Confirmed
                    : RegistrationStatus.Cancelled
            };

            // The most recent past event is left unmarked, to try out attendance.
            var attendanceRecorded = item.EndDate < now.AddDays(-3);
            if (attendanceRecorded && registration.Status == RegistrationStatus.Confirmed)
            {
                registration.Attendance = new Attendance
                {
                    AttendanceStatus = n % 5 == 4 ? AttendanceStatus.Absent : AttendanceStatus.Attended,
                    RecordedAt = item.EndDate,
                    RecordedBy = item.Organizer
                };
            }

            item.Registrations.Add(registration);
        }
    }
}
