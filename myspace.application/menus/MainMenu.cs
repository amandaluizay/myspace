using myspace.application.interfaces;
using myspace.application.menus.dividers;
using Options = myspace.application.models.options.PersonalTaskOptions;

namespace myspace.application.menus
{
    public class MainMenu(IPersonalTaskService personalTaskService) : PersonalTaskMenu(personalTaskService)
    {
        private readonly IPersonalTaskService _personalTaskService = personalTaskService;

        public static void DisplayLogo()
        {
            string logo = @"                                 (O)
                                                  __--|--__
                                          .------~---------~-----.
                                          | .------------------. |
                                          | |                  | |
                                          | |   .'''.  .'''.   | |
                                          | |   :    ''    :   | |
                                          | |   :          :   | |
                                          | |    '.      .'    | |
                                          | |      '.  .'      | |
                    .------------.        | |        ''        | |  .------------.
                    | O          |        | `------------------' |  |            |
                    | O   .-----.|        `.____________________.'  |.-----.     |
                    | O .'      ||          `-------.  .-------'    ||      `.   |
                    |o*.'       ||   .--.      ____.'  `.____       ||       `.  |
                    |.-'        || .-~--~-----~--------------~----. ||        `-.|
                    ||          || |AST  .---------.|.--------.|()| ||          ||
                    ||          || |     `---------'|`-o-=----'|  | ||          ||
                    |`-._    AST|| |-*-*------------| *--  (==)|  | ||AST    _.-'|
                    |    ~-.____|| |  myspace       |          |  | ||____.-~    |
                    `------------' `------------------------------' `------------'";

            Console.WriteLine(logo);
            Console.WriteLine("\n");
        }

        public async Task DisplayWelcomeMenuAsync(CancellationToken cancellationToken = default)
        {
            Console.Clear();
            DisplayLogo();

            string message = "Welcome to MySpace Task Manager!";
            Console.WriteLine(message);
            Console.WriteLine(Dividers.Ddefault);

            var allTasks = await _personalTaskService.GetTodayTasksCountAsync(cancellationToken);
            var allPendingTasks = await _personalTaskService.GetTodayPendingTasksCountAsync(cancellationToken);

            if (allTasks == 0)
            {
                Console.WriteLine("You have no tasks for today.");
                // display main menu
            }
            else
            {
                message = "You have {0} tasks for today, {1} tasks pending.";
                Console.WriteLine(string.Format(message, allTasks, allPendingTasks));
                Console.WriteLine(Dividers.Ddefault);

                string options = $"1- {Options.ViewTasks}\n" +
                                 $"2- {Options.ViewPendingTasks}\n" +
                                 $"3- {Options.Continue}\n";

                Console.WriteLine(options);
                var response = Console.ReadLine();

                switch (response)
                {
                    case "1":
                        await DisplayTodayTasksAsync(cancellationToken);
                        break;
                    case "2":
                        await DisplayPendingTasksAsync(cancellationToken);
                        break;
                    case "3":
                        Console.WriteLine("Continuing...");
                        // display main menu
                        break;
                    default:
                        Console.WriteLine("Invalid option. Please try again.");
                        break;
                }
            }
        }

        public void DisplayMainMenuAsync()
        {
            Console.Clear();
            DisplayLogo();

            string message = "Main Menu";
            Console.WriteLine(message);

            Console.WriteLine(Dividers.Ddefault);

            string options = $"1- {Options.AddTask}\n" +
                             $"2- {Options.ViewTasks}\n" +
                             $"3- {Options.RemoveTask}\n" +
                             $"4- {Options.ViewPendingTasks}\n" +
                             $"5- {Options.ViewOverdueTasks}\n" +
                             $"6- {Options.AllTasks}\n" +
                             $"7- {Options.Exit}\n";

            Console.WriteLine(options);

            var response = Console.ReadLine();

            switch (response)
            {
                case "1":
                    Console.WriteLine("Add Task selected.");
                    // Call method to add task
                    break;
                case "2":
                    Console.WriteLine("View Tasks selected.");
                    // Call method to view tasks
                    break;
                case "3":
                    Console.WriteLine("Remove Task selected.");
                    // Call method to remove task
                    break;
                case "4":
                    Console.WriteLine("View Pending Tasks selected.");
                    // Call method to view pending tasks
                    break;
                case "5":
                    Console.WriteLine("View Overdue Tasks selected.");
                    // Call method to view overdue tasks
                    break;
                case "6":
                    Console.WriteLine("View All Tasks selected.");
                    break;
                case "7":
                    Console.WriteLine("Exiting...");
                    break;
                default:
                    Console.WriteLine("Invalid option. Please try again.");
                    break;

            }
        }
    }
}