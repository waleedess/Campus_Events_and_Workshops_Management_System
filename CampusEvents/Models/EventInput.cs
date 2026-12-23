// Member 4
using System.ComponentModel.DataAnnotations;

namespace CampusEvents.Models;

// The fields an organizer may fill in. The form binds to this class and never to
// Event, so a crafted request cannot change the owner, status or seat count.
public class EventInput : IValidatableObject
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(120, ErrorMessage = "Use at most {1} characters.")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Required(ErrorMessage = "Describe the event.")]
    [StringLength(4000, ErrorMessage = "Use at most {1} characters.")]
    public string Description { get; set; } = "";

    [StringLength(1000, ErrorMessage = "Use at most {1} characters.")]
    [Display(Name = "What students need (optional)")]
    public string? Requirements { get; set; }

    [Required(ErrorMessage = "Enter the venue.")]
    [StringLength(150, ErrorMessage = "Use at most {1} characters.")]
    public string Venue { get; set; } = "";

    [Required(ErrorMessage = "Choose when the event starts.")]
    [Display(Name = "Starts")]
    public DateTime? StartDate { get; set; }

    [Required(ErrorMessage = "Choose when the event ends.")]
    [Display(Name = "Ends")]
    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "Choose the last moment to register.")]
    [Display(Name = "Register by")]
    public DateTime? RegistrationDeadline { get; set; }

    [Required(ErrorMessage = "Enter the number of seats.")]
    [Range(1, 10000, ErrorMessage = "Enter a number from {1} to {2}.")]
    [Display(Name = "Seats")]
    public int? Capacity { get; set; }

    // Member 4
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate <= StartDate)
        {
            yield return new ValidationResult("The event must end after it starts.", [nameof(EndDate)]);
        }

        if (RegistrationDeadline > StartDate)
        {
            yield return new ValidationResult(
                "Registration must close before the event starts.", [nameof(RegistrationDeadline)]);
        }
    }
}
