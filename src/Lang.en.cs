using System.Collections.Generic;

static class LangEn
{
    public static readonly Dictionary<string, string> Strings = new Dictionary<string, string>
    {
        // mascot remarks
        { "idle.1", "Your keyboard is calling... it needs a bath" },
        { "idle.2", "Ready? Hit Start and let's scrub" },
        { "idle.3", "Looks like it's been a while, huh?" },
        { "clean.1", "Wipe away, I've got everything covered" },
        { "clean.2", "Which year are these crumbs from, exactly?" },
        { "clean.3", "The trackpad is shining! Almost." },
        { "clean.4", "The space bar thanks you from the heart" },
        { "clean.5", "Smells like sanitizer... I love it" },
        { "clean.6", "If you find a chip under the keys, don't eat it" },
        { "clean.7", "Clean work! Literally." },
        { "done", "Done! Squeaky clean" },
        { "cancelled", "Cleaning cancelled. Everything is unlocked" },
        { "unlocked", "Unlocked. Everything works again" },

        // main window
        { "main.title", "Cleaning settings" },
        { "row.duration", "Duration" },
        { "row.devices", "Locked devices" },
        { "btn.start", "Start cleaning" },
        { "btn.cancel", "Cancel" },
        { "status.ready", "Ready" },
        { "status.cleaning", "Cleaning in progress" },
        { "status.done", "Finished" },
        { "hint.esc", "Hold Esc for 3 seconds to unlock." },
        { "hint.escHolding", "Keep holding Esc... {0:0.0}" },
        { "cd.caption", "Unlocks automatically when the timer ends" },
        { "dev.keyboard", "Keyboard" },
        { "dev.mouse", "Mouse" },
        { "dev.touch", "Touch screen" },
        { "dev.none", "Nothing selected" },
        { "dev.sep", " + " },

        // durations
        { "dur.30", "30 seconds" },
        { "dur.60", "1 minute" },
        { "dur.120", "2 minutes" },
        { "dur.180", "3 minutes" },
        { "dur.300", "5 minutes" },
        { "dur.600", "10 minutes" },
        { "dur.custom", "Custom..." },
        { "dur.seconds", "seconds" },

        // settings
        { "set.title", "Settings" },
        { "set.general", "General" },
        { "set.language", "Language" },
        { "set.duration", "Cleaning duration" },
        { "set.devices", "Device locking" },
        { "set.about", "About CrabScrub" },
        { "set.notify", "Notify and play a sound when cleaning ends" },
        { "set.lockKeyboard", "Lock keyboard" },
        { "set.lockMouse", "Lock mouse" },
        { "set.lockTouch", "Lock touch screen" },
        { "set.close", "Close" },

        // about
        { "about.desc", "Locks your keyboard, mouse and touch screen for a set time so you can clean them without accidental input." },
        { "about.oss", "Free and open-source software (MIT License)." },
        { "about.repo", "GitHub repository" },
        { "about.dev", "Developed by {0}" },

        // notifications and errors
        { "note.done", "Cleaning finished. Everything is unlocked." },
        { "err.lock", "CrabScrub couldn't lock the input, so nothing was locked." },
        { "err.nodevice", "Select at least one device to lock (Settings > Device locking)." },
        { "err.unlock", "CrabScrub couldn't release its input hooks cleanly. Input is no longer blocked; restart CrabScrub if anything still misbehaves." },
        { "err.generic", "Something went wrong and input was unlocked.\n\n{0}" }
    };
}
