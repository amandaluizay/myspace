# Visual assets

All asset choices are centralized in:

`myspace.screen/Configuration/VisualAssets.cs`

You do not need to rename images to fixed names. Place any PNG, JPG or JPEG file in this `Assets` folder, then change only its file name and display mode in `VisualAssets.cs`.

Example:

```csharp
public static Asset HeaderElement { get; } =
    new("my new banner.png", DisplayMode.Fit);
```

## Display modes

- `Fill`: preserves the aspect ratio and crops edges to fill the block.
- `Fit`: preserves the aspect ratio and shows the complete image.
- `Stretch`: fills the exact block dimensions and may distort the image.
- `Tile`: repeats the image horizontally and vertically at its original size.
- `Center`: shows the image at its original size, centered without repetition.

The configured slots are:

- `OuterWindowBackground`
- `InnerWindowBackground`
- `MainPhoto`
- `TaskMenuBackground`
- `MainPanelBackground`
- `HeaderElement`
- `CalendarBackground`
- `CalendarElement`
- `CalendarFooterElement`
- `TodoListBackground`
- `TodoHeaderElement`
- `TodoAccentElement`
- `TodoFooterElement`
- `FinancialIcon`
- `HealthIcon`
- `SelfcareIcon`
- `HobbiesIcon`
- `KnowledgeIcon`
- `WorkIcon`
- `OtherIcon`

The banner slot is 660 × 118 px. The calendar character slot is approximately 130 × 342 px after padding and displays the current image using the mode selected in `VisualAssets.cs`.

The todo panel is 550 × 700 px. After its 18 px internal margins, the recommended asset areas are:

- `TodoHeaderElement`: 386 × 125 px (same aspect ratio as the current 928 × 300 PNG).
- `TodoAccentElement`: 48 × 48 px.
- `TodoFooterElement`: 52 × 52 px.

All three use their own layout area and do not overlap task text, time, or scrolling.

`CalendarFooterElement` fills the remaining horizontal strip below the calendar inside the 660 px calendar block. Its height follows the available window height and is approximately 95–100 px in the maximized layout, so use `Fit` for a complete decorative PNG or `Fill` for a banner that may be cropped.
