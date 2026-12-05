# Multiplatform Location Tracker — .NET MAUI

A C#/.NET MAUI student project that stores on-device GPS observations in SQLite and draws an approximate **density heat map** using colored translucent `Circle` elements on `Microsoft.Maui.Controls.Maps.Map`. Blue represents low density; orange/red represent higher density. The design is inspired by the provided two-phone assignment reference image, rather than an exact recreation.

## Prerequisites

- Visual Studio 2022 or later with **.NET MAUI development** workload and a supported .NET 10 SDK/workload.
- Android emulator with Google Play services, or a physical Android phone. iOS builds require a configured Mac with Xcode.
- **Google Maps SDK for Android key**. Enable the Maps SDK for Android in Google Cloud; set its API key in `Platforms/Android/AndroidManifest.xml` in place of `REPLACE_WITH_YOUR_ANDROID_MAPS_API_KEY`. Configure app restrictions as appropriate. **Do not commit a production credential.**

## Run

1. Open `LocationTrackerProject.csproj` in Visual Studio.
2. Restore NuGet packages; select Android emulator/device (or iOS on a Mac).
3. Replace the Android Google Maps key placeholder.
4. Build and run. Grant foreground location permission when prompted.
5. Tap **Start tracking** and travel to record distinct points. The app also saves a point after a maximum interval to capture stationary visits. Tap **Stop** to end sampling.
6. Tap **Refresh map** to reconstruct density from saved SQLite records.
7. Capture a screenshot of the **running app**, and replace the placeholder in the Word submission document. Upload this code to your own GitHub repository and insert the actual public GitHub URL in the Word document.

## Technical design

- `LocationRecord`: model with latitude, longitude, timestamp (UTC), accuracy.
- `LocationRepository`: isolated SQLite persistence with an initialized table.
- `MainPage`: permission handling, foreground location polling at 10-second intervals, distance/time-based sampling, and map visualization.
- Heat cells are approximately 65 m by 65 m, using a latitude-adjusted longitude step; overlapping 82 m circles express relative sampling density. This is a **simple heat-map approximation**, not a native continuous Gaussian heatmap. More precise heatmaps would use a custom native renderer or specialized SDK.
- At most 2,000 recent points are rendered to keep the demo responsive.

## Responsible handling of location information

- Foreground-only GPS polling; on leaving the page, tracking stops.
- SQLite data stays on the device; no remote upload or analytics.
- Users must grant OS location permission. Location history can be sensitive; avoid publicly sharing real raw GPS traces.
- The app does not currently provide record deletion/export or background tracking. Consider them follow-up features, not included in this assignment implementation.

## Submission checklist

- [ ] Project runs with a real Maps API key / suitable device or emulator.
- [ ] Real GPS points are saved in SQLite and visible as a density map.
- [ ] Replace the Word document's screenshot placeholder with an actual device screenshot.
- [ ] Upload the files to your GitHub repository; replace `[YOUR GITHUB URL]` with the URL.
- [ ] Submit the completed Word document with screenshot and link.

## References

- https://learn.microsoft.com/dotnet/maui/user-interface/controls/map
- https://learn.microsoft.com/dotnet/maui/platform-integration/device/geolocation
- https://learn.microsoft.com/dotnet/maui/data-cloud/database-sqlite
- https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions
