using myspace.domain.enums;

namespace myspace.screen.Configuration;

public static class VisualAssets
{
    public enum DisplayMode { Fill, Fit, Stretch, Tile, Center }

    public sealed class Asset(string key, string label, string fileName, DisplayMode mode, double opacity = 1d)
    {
        public string Key { get; } = key;
        public string Label { get; } = label;
        public string DefaultFileName { get; } = fileName;
        public DisplayMode DefaultMode { get; } = mode;
        public double DefaultOpacity { get; } = opacity;
        public string FileName { get; set; } = fileName;
        public DisplayMode Mode { get; set; } = mode;
        public double Opacity { get; set; } = opacity;

        public void Reset()
        {
            FileName = DefaultFileName;
            Mode = DefaultMode;
            Opacity = DefaultOpacity;
        }
    }

    public static event EventHandler? Changed;

    public static Asset OuterWindowBackground { get; } = new("outer-window", "Outer window background", "4", DisplayMode.Tile, 0.08);
    public static Asset InnerWindowBackground { get; } = new("inner-window", "Inner window background", "outer-window-background.jpeg", DisplayMode.Fill, 0.05);
    public static Asset MainPhoto { get; } = new("main-photo", "Main photo", "main-photo.jpeg", DisplayMode.Fill);
    public static Asset TaskMenuBackground { get; } = new("task-menu", "Task menu background", "", DisplayMode.Fill);
    public static Asset MainPanelBackground { get; } = new("main-panel", "Overview background", "", DisplayMode.Fill);
    public static Asset HeaderElement { get; } = new("calendar-header", "Calendar header image", "Novo Projeto (6).png", DisplayMode.Fill);
    public static Asset AddTaskBackground { get; } = new("add-task-background", "Add task background", "", DisplayMode.Fill);
    public static Asset AddTaskElement { get; } = new("add-task-element", "Add task side image", "Novo Projeto (7).png", DisplayMode.Fill);
    public static Asset TodoListBackground { get; } = new("todo-background", "Task list background", "swirle.jpeg", DisplayMode.Fill);
    public static Asset TodoHeaderElement { get; } = new("todo-header", "Task list header image", "nana final.png", DisplayMode.Fit);
    public static Asset TodoAccentElement { get; } = new("todo-accent", "Task list accent", "silv.png", DisplayMode.Fit);
    public static Asset TodoFooterElement { get; } = new("todo-footer", "Task list footer", "gato.png", DisplayMode.Fit);
    public static Asset CalendarBackground { get; } = new("calendar-background", "Calendar background", "download (53)", DisplayMode.Fill);
    public static Asset CalendarElement { get; } = new("calendar-element", "Calendar side image", "Novo Projeto (4).png", DisplayMode.Fit);
    public static Asset CalendarFooterElement { get; } = new("calendar-footer", "Calendar footer", "header-element.png", DisplayMode.Fill);
    public static Asset FinancialIcon { get; } = new("topic-financial", "Financial topic icon", "", DisplayMode.Fit);
    public static Asset HealthIcon { get; } = new("topic-health", "Health topic icon", "", DisplayMode.Fit);
    public static Asset SelfcareIcon { get; } = new("topic-selfcare", "Self-care topic icon", "", DisplayMode.Fit);
    public static Asset HobbiesIcon { get; } = new("topic-hobbies", "Hobbies topic icon", "", DisplayMode.Fit);
    public static Asset KnowledgeIcon { get; } = new("topic-knowledge", "Knowledge topic icon", "", DisplayMode.Fit);
    public static Asset WorkIcon { get; } = new("topic-work", "Work topic icon", "", DisplayMode.Fit);
    public static Asset OtherIcon { get; } = new("topic-other", "Other topic icon", "", DisplayMode.Fit);

    public static IReadOnlyList<Asset> All { get; } =
    [
        OuterWindowBackground, InnerWindowBackground, MainPhoto, TaskMenuBackground,
        MainPanelBackground, HeaderElement, AddTaskBackground, AddTaskElement,
        TodoListBackground, TodoHeaderElement, TodoAccentElement, TodoFooterElement,
        CalendarBackground, CalendarElement, CalendarFooterElement,
        FinancialIcon, HealthIcon, SelfcareIcon, HobbiesIcon, KnowledgeIcon, WorkIcon, OtherIcon
    ];

    public static void NotifyChanged() => Changed?.Invoke(null, EventArgs.Empty);

    public static Asset GetTopicIcon(ETaskTopic topic) => topic switch
    {
        ETaskTopic.Financial => FinancialIcon,
        ETaskTopic.Health => HealthIcon,
        ETaskTopic.Selfcare => SelfcareIcon,
        ETaskTopic.Hobbies => HobbiesIcon,
        ETaskTopic.Knowlege => KnowledgeIcon,
        ETaskTopic.Work => WorkIcon,
        _ => OtherIcon
    };
}
