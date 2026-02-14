# AE Git Difference

A WPF desktop tool to extract files added/modified between two commits on a selected branch using LibGit2Sharp. It preserves repository-relative paths, supports parallel extraction, and remembers your last selections via a simple cache.

## Features
- Browse a local Git repository and select a branch.
- Pick two commits and export added/modified files between them to an output folder.
- Preserves directory structure under the output path.
- Writes a `Deleted.txt` summary for deleted files in the range.
- Parallel file extraction for faster I/O.
- Caches last used project path, branch, commits, and output folder.
- Modern theming via app-wide resource dictionaries.

## Tech
- .NET 10, WPF
- LibGit2Sharp (0.31.0)
- XAML styling with `Themes/Colors.xaml` and `Themes/Controls.xaml`

## Getting Started
1. Prerequisites:
   - Windows with .NET 10 SDK
   - Visual Studio 2026
2. Clone and open the solution in Visual Studio.
3. Build and run. Use “Browse” to select your repo and output path, choose branch and commits, then click “Apply”.

## Usage Notes
- Only non-remote branches are listed.
- If the commit range does not produce results one way, the app inverts the range automatically.
- Cache file `MyChoices.txt` stores last selections in the app’s working directory.

## Project Structure
- `MainWindow.xaml` / `MainWindow.xaml.cs`: UI and logic.
- `Themes/Colors.xaml`: modern light palette tokens (Primary, Accent, Text, Surface, Background).
- `Themes/Controls.xaml`: implicit styles for `Button`, `TextBox`, `ComboBox`, `Label`, `Window`.
- `Cache/`: `CachingService`, `CacheModel`, `CachingKeys` for persistence.

## Screenshots
- <img width="784" height="461" alt="image" src="https://github.com/user-attachments/assets/099a5dd9-addd-46bb-b8e8-ccca64c7a932" />


## Build
- Restore packages and build:
  - LibGit2Sharp via NuGet
- Target framework: `net10.0-windows`
- `UseWPF` enabled in the project file.

## License
Add your preferred license (e.g., MIT) in `LICENSE`.

## Acknowledgements
- LibGit2Sharp
- Inspiration from modern UI palettes (Indigo/Teal neutral light theme)
