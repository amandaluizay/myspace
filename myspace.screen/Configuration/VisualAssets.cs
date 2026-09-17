using myspace.domain.enums;

namespace myspace.screen.Configuration;

/// <summary>
/// Single place to choose every visual asset and how it is displayed.
/// Change only the file name and display mode below when replacing an image.
/// File names are resolved from the myspace.screen/Assets folder.
/// </summary>
public static class VisualAssets
{
    public enum DisplayMode
    {
        /// <summary>Preserves proportion and crops the edges to fill the block.</summary>
        Fill,

        /// <summary>Preserves proportion and shows the entire image without cropping.</summary>
        Fit,

        /// <summary>Distorts the image when necessary to fill the exact block size.</summary>
        Stretch,

        /// <summary>Repeats the image horizontally and vertically at its original size.</summary>
        Tile,

        /// <summary>Shows the image at its original size, centered and without repetition.</summary>
        Center
    }

    public sealed record Asset(string FileName, DisplayMode Mode);

    // Window layers
    public static Asset OuterWindowBackground { get; } = new("4", DisplayMode.Tile);
    public static Asset InnerWindowBackground { get; } = new("outer-window-background.jpeg", DisplayMode.Fill);

    // Main screen blocks
    public static Asset MainPhoto { get; } = new("main-photo.jpeg", DisplayMode.Fill);
    public static Asset TaskMenuBackground { get; } = new("", DisplayMode.Fill);
    public static Asset MainPanelBackground { get; } = new("", DisplayMode.Fill);
    public static Asset HeaderElement { get; } = new("Novo Projeto (6).png", DisplayMode.Fill);

    // Add task modal
    public static Asset AddTaskBackground { get; } = new("", DisplayMode.Fill);
    public static Asset AddTaskElement { get; } = new("Novo Projeto (7).png", DisplayMode.Fill);

    // Today's to-do list
    public static Asset TodoListBackground { get; } = new("swirle.jpeg", DisplayMode.Fill);
    public static Asset TodoHeaderElement { get; } = new("nana final.png", DisplayMode.Fit);
    public static Asset TodoAccentElement { get; } = new("silv.png", DisplayMode.Fit);
    public static Asset TodoFooterElement { get; } = new("gato.png", DisplayMode.Fit);

    // Task topic icons
    public static Asset FinancialIcon { get; } = new("", DisplayMode.Fit);
    public static Asset HealthIcon { get; } = new("", DisplayMode.Fit);
    public static Asset SelfcareIcon { get; } = new("", DisplayMode.Fit);
    public static Asset HobbiesIcon { get; } = new("", DisplayMode.Fit);
    public static Asset KnowledgeIcon { get; } = new("", DisplayMode.Fit);
    public static Asset WorkIcon { get; } = new("", DisplayMode.Fit);
    public static Asset OtherIcon { get; } = new("", DisplayMode.Fit);

    // Calendar
    public static Asset CalendarBackground { get; } = new("download (53)", DisplayMode.Fill);
    public static Asset CalendarElement { get; } = new("Novo Projeto (4).png", DisplayMode.Fit);
    public static Asset CalendarFooterElement { get; } = new("header-element.png", DisplayMode.Fill);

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
