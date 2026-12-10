using Microsoft.EntityFrameworkCore.ChangeTracking;
using myspace.domain.enums;
using System.ComponentModel.DataAnnotations;

namespace myspace.database.entities.validators
{
    public static class PersonalTaskEntityValidator
    {
        public static void Validate(
        this IEnumerable<EntityEntry<PersonalTask>> entries)
        {
            foreach (var entity in entries.Select(i=> i.Entity))
            {
                if (entity.TaskType == ETaskType.Current)
                    SchedluedCronValidate(entity, ".Recurring tasks need to have a cron value to be scheduled");

                if (entity.Status == ETaskStatus.Missed || entity.Status == ETaskStatus.Canceled)
                    ClosedReasonValidate(entity, $"when task is {entity.Status}");
            }
        }

        private static void SchedluedCronValidate(PersonalTask entity, string? reason)
        {
            if (string.IsNullOrEmpty(entity.SchedluedCron))
            {
                var message = $"Scheduled Cron is required" + reason;
                throw new ValidationException(message);
            }
        }

        private static void ClosedReasonValidate(PersonalTask entity, string reason)
        {
            if (string.IsNullOrEmpty(entity.ClosedReason))
            {
                var message = $"Closed Reason is required" + reason;
                throw new ValidationException(message);
            }

        }
    }
}
