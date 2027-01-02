# SpriteEditor

SpriteEditor is a simple drawing program for Windows. It's made for **sprites** and **pixel art**: the small pictures, drawn square by square, that you see in games and icons.

If you've used Paint.NET, it will feel familiar. If you haven't, the guide below explains everything in plain English.

![SpriteEditor with a small potion bottle being drawn](docs/images/main-window.png)

Built by Scott Tunstall with Nemochonk.

## Quick start

You need a PC with 64-bit Windows 10 or 11. There's no ready-made installer to download yet, so setting it up takes a few steps, but you only do steps 1 to 3 once.

### Get it running

1. **Install the .NET 10 SDK.** This is a free kit from Microsoft that SpriteEditor needs. On the [.NET 10 download page](https://dotnet.microsoft.com/download/dotnet/10.0), find the **SDK** section, choose the Windows **x64** installer, and run it.
2. **Download SpriteEditor.** At the top of [the project's page](https://github.com/ScottTunstall/SpriteEditor), click the green **Code** button, then **Download ZIP**.
3. **Unpack it.** Right-click the file you downloaded and choose **Extract All**. Open the new folder, and keep going until you can see a file called `SpriteEditor.sln`.
4. **Start it.** Click the address bar at the top of that folder window, type `cmd` and press **Enter**. A black window opens. Type this into it and press **Enter**:

   ```
   dotnet run --project src/SpriteEditor
   ```

The first time can take a minute or so. Leave the black window open while you use SpriteEditor. Next time, you only need step 4.

### Draw your first sprite

1. SpriteEditor opens with a blank picture, 32 squares wide and 32 high.
2. Press **P** for the Pencil.
3. Click a colour in the **Palette** window.
4. Click or drag on the picture to draw. Press **Ctrl+Z** if you make a mistake.
5. Press **Ctrl+S**, give your picture a name, and click **Save**.

That's it. You've made a sprite.

## User guide

1. [Finding your way around](docs/getting-around/README.md): what everything on the screen is for
2. [Opening, saving and printing](docs/files/README.md): new pictures, tabs, file types, recent files and settings
3. [Drawing and painting](docs/drawing/README.md): every drawing tool, and how to undo
4. [Colours and palettes](docs/colours/README.md): choosing colours, and loading and saving sets of them
5. [Selecting, moving and copying](docs/selecting/README.md): working on just one part of a picture
6. [Adding text](docs/text/README.md): typing words onto a picture
7. [Zooming and the preview](docs/zoom-and-preview/README.md): getting closer, and seeing how your sprite will look in a game
8. [Resizing, cropping and turning](docs/size-and-rotation/README.md): changing the size or direction of a picture
9. [Drawing with the number pad](docs/number-pad/README.md): placing single pixels without the mouse
10. [Keyboard shortcuts](docs/shortcuts/README.md): every shortcut in one place
11. [Common problems](docs/help/README.md): quick fixes when something looks wrong

---

*For programmers: see [how the project is put together](CONTRIBUTING.md), [what it should do](REQUIREMENTS.md), [what is left to do](LEDGER.md), and [how to build the Windows installer](setup/README.md).*
