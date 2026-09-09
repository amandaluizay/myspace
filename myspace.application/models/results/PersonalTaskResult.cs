using myspace.database.entities;

namespace myspace.application.models.results
{
    public class PersonalTaskResult : Result
    {
        public IEnumerable<PersonalTask>? ConflictTasks { get; set; }
        public PersonalTaskResult(bool isSuccess, string message, IEnumerable<PersonalTask>? conflictTasks = null) : base(isSuccess, message)
        {
            ConflictTasks = conflictTasks;
        }
    }
}
