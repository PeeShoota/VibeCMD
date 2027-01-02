# VibeCMD

A stateless, minimalist, monochrome Linux command utility built with C# and Avalonia (`SimpleTheme`), designed for a keyboard-first workflow and floating windows (including Niri without client-side decorations).

> **Environment Note:** VibeCMD has been tested on **Arch (Specifically Manjaro on Bare Metal)** and **Fedora 44 Workstation (Virtual Machine in GNOME Boxes)** by me. Other distributions or window managers may work, but are untested.
>
> **When following this guide:** Replace any references within the commands to ‘youruser’ with the actual user you are using before executing them, though this should be obvious.

## Features

* **Build & Explain Modes:** Generate Linux commands from natural-language prompts or break down existing commands.

* **Plain-Text Output:** Enforces plain text with uppercase labels (`COMMAND:`, `BREAKDOWN:`, and conditional `WARNING:`) and hyphenated lists—no raw Markdown clutter.

* **Conditional Risk Warnings:** Displays a `WARNING:` section only for destructive, data-modifying, permission-changing, or privileged commands.

* **One-Click Command Copy:** Extracts and copies just the command portion cleanly to the clipboard.

* **Stateless Configuration:** Reads your API key directly from `~/groqapi.txt` on launch without storing session state.

## AI Setup (`~/groqapi.txt`)

VibeCMD talks to an OpenAI-compatible chat completions endpoint (Groq) and defaults to `openai/gpt-oss-20b`.

1. Create `~/groqapi.txt` in your home directory:

   ```
   cat << 'EOF' > ~/groqapi.txt
   GROQ_API_KEY="your_groq_api_key_here"
   # Optional: override the default model (openai/gpt-oss-20b)
   LLM_MODEL="openai/gpt-oss-20b"
   EOF
   chmod 600 ~/groqapi.txt
   
   ```

2. Verify the file is readable and contains your key before launching VibeCMD.

## Prerequisites & Building

On the **Arch** base, install .NET and git with `pacman`:

```
sudo pacman -S git dotnet

```
On the **Fedora (44 and above)** base, install .NET and git with `dnf`:

```
sudo dnf install git dotnet-sdk-11.0

```

Clone the repository and build the project:

```
git clone https://github.com/PeeShoota/VibeCMD
cd VibeCMD
dotnet build

```

The debug binary will be produced at:

```
/home/youruser/VibeCMD/bin/Debug/net11.0/VibeCMD

```

## Usage

1. Launch **VibeCMD** from your application launcher or terminal.

2. Confirm the status banner shows your API key loaded from `~/groqapi.txt`.

3. Choose **Build** (describe what you want to do) or **Explain** (paste a command to inspect).

4. Enter your request and run it to view `COMMAND:`, `BREAKDOWN:`, and any `WARNING:` notes.

5. Use **Copy Command** to copy the extracted command into your clipboard.

## Desktop Launcher (`.desktop`)

Save the following entry to `~/.local/share/applications/vibecmd.desktop` (with a `512x512` icon placed at `~/.local/share/icons/vibecmd.png`):

```
mkdir -p ~/.local/share/applications && cat << 'EOF' > ~/.local/share/applications/vibecmd.desktop
[Desktop Entry]
Type=Application
Name=VibeCMD
Comment=Minimalist AI-powered Linux command builder and explainer
Exec=/home/youruser/VibeCMD/bin/Debug/net11.0/VibeCMD
Path=/home/youruser/VibeCMD/bin/Debug/net11.0
Icon=/home/youruser/.local/share/icons/vibecmd.png
Terminal=false
Categories=Utility;Development;
StartupNotify=true
EOF
update-desktop-database ~/.local/share/applications

```
For the Icon, use the vibecmd.png in your cloned repository and place it into ~/.local/share/icons.
Refresh your desktop database if needed:

```
update-desktop-database ~/.local/share/applications

```
