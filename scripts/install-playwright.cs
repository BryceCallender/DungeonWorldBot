#!/usr/bin/env dotnet
// Downloads the browser the dashboard's UI tests (tests/DungeonWorldBot.Dashboard.UITests) drive, once per machine and
// again after Playwright's version changes. Without PowerShell, which Playwright's own playwright.ps1 needs.
//
//     dotnet run scripts/install-playwright.cs
//
// Then:
//
//     dotnet test tests/DungeonWorldBot.Dashboard.UITests
//
// Playwright's version comes from Directory.Packages.props, as the tests' does, so it installs the browser they look for.
#:package Microsoft.Playwright

return Microsoft.Playwright.Program.Main(["install", "chromium"]);
