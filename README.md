# Night Screen

A small Windows app that dims your screen as low as you like and switches to a warm, dark night screen on a daily timer.

![Night Screen window](screenshot.png)

## Install

1. Download `NightScreen.exe` from the [latest release](../../releases/latest).
2. Put it in a folder of its own, such as `Documents\Night Screen`. It saves its settings next to itself.
3. Open it. If Windows says .NET is missing, install the **.NET 10 Desktop Runtime (x64)** from [Microsoft](https://dotnet.microsoft.com/download/dotnet/10.0) and open the app again.

It runs entirely on your PC. There is no account, and the app never connects to the internet.

The app is not code-signed, so Windows may warn about it or block it. If you would rather not run a downloaded exe, you can read the source and build it yourself.

## Use

- **Brightness** lowers the laptop's real backlight. Below 20% it also darkens the picture, going darker than Windows allows.
- **Night brightness** and **Night warmth** set how the night screen looks.
- **Timer** turns the night screen on and off at the times you choose, every day. Pick a time or type one.
- Use the top switch to turn the night screen on or off by hand. The timer takes over again at its next change.

Keep the window open or minimized for the timer to work. Closing the app puts your screen back to normal.

## Limits

- Tested on one Windows 11 laptop, without an external monitor.
- On external monitors the app should darken and warm the picture, but it does not control their backlight.

## Build

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows.

```powershell
cd src
dotnet publish
```

The finished `NightScreen.exe` is copied to the folder above `src`.

## License

[MIT](LICENSE)
