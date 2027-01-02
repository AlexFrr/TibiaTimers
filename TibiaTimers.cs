// TibiaTimers - automatic timers for your Tibia action-bar slots.
//
// Setup: open a Tibia screenshot, drag a box around a slot (e.g. Berserk Potion) and
// give it a duration. In game: clicking that slot (or pressing a key you assign)
// starts a countdown that sits next to the slot, click-through, and can be moved.
//
// TibiaTimers never reads from, injects into or sends anything to the Tibia client.
// It only checks your own mouse button / key state (GetAsyncKeyState), asks Windows
// where the Tibia window is, and reads screenshots Tibia itself saved.
//
// Written for the C# 5 compiler that ships with Windows (.NET Framework 4.x).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("TibiaTimers")]
[assembly: System.Reflection.AssemblyProduct("TibiaTimers")]
[assembly: System.Reflection.AssemblyVersion("1.30.4.0")]

namespace TibiaTimers
{
    // ======================================================================
    // What's new - newest first. Shown in a small window after an update.
    // ======================================================================
    static class ChangeLog
    {
        public static readonly string[][] Entries =
        {
            new string[] { "1.30.4",
                "Your own pictures (e.g. pasted with Ctrl + Alt + V): Alt + V in Tibia hides / shows them all. Crop one: hold Ctrl + Alt and drag from the side (or corner) you want to cut - the full picture is kept, so you can drag it bigger again any time. They also stay above the button pictures (Ice, Poison, cities ...) now." },
            new string[] { "1.30.3",
                "Button pictures: \"ANK\" is recognised as Ankrahmun (gets the Ankrahmun picture by itself)." },
            new string[] { "1.30.2",
                "The tray icon comes back by itself when Windows restarts the taskbar (it used to vanish until TibiaTimers was restarted)." },
            new string[] { "1.30.1",
                "Bookings of a spawn (Ctrl + Alt + B): the window opens big enough and remembers the size you give it. Fix: it could freeze for 10 seconds and more (a booked name TibiaData didn't know redrew the page over and over); scrolling the spawn list is smooth now." },
            new string[] { "1.30.0",
                "Paste a picture onto Tibia: copy any picture (browser \"Copy image\", Snipping Tool, a file, a link), press Ctrl + Alt + V in Tibia - it appears where your mouse is. Hold Ctrl and drag to move, Alt + drag to resize, Ctrl + right click to remove it. It's kept like your other pictures and shows in OBS too. The key can be changed on the Hotkeys page." },
            new string[] { "1.29.26",
                "Spawn / timer cards get wider when needed - booking lines are no longer cut off with \"...\"." },
            new string[] { "1.29.25",
                "Fix: the badge and other overlays could vanish behind Tibia when you clicked into it." },
            new string[] { "1.29.24",
                "Button pictures: screenshots of a character on another profile are no longer read for yours (they had switched your pictures off). A screenshot with far fewer buttons than you have is ignored too. Your pictures are restored once from your newest own screenshot." },
            new string[] { "1.29.23",
                "Raid messages: \"Spectral scum is invading the towns!\" is recognised (world task - Thais, Carlin, Ab'Dendriel, Liberty Bay)." },
            new string[] { "1.29.22",
                "Tray menu: \"Update button pictures now\" and \"Update button pictures with every new screenshot\" (on / off)." },
            new string[] { "1.29.21",
                "Button pictures: a plain right click on one in Tibia opens the menu (read the newest screenshot again, read new screenshots by itself on / off, hide it) - no Ctrl needed. Both switches are now at the top of the Pictures page." },
            new string[] { "1.29.20",
                "Button pictures (cities etc.): hold Ctrl and right click one on your action bar - read the newest screenshot again, switch reading new screenshots by itself on / off, or hide that picture." },
            new string[] { "1.29.19",
                "Text buttons: a screenshot taken before this version (or while TibiaTimers was closed) is read too, right at the start." },
            new string[] { "1.29.18",
                "Quick timer window: \"How long\" is back in sight (a long hint pushed it out of the window), everything is in one column, and the window grows with what you paste - it can scroll and the bottom is never cut off." },
            new string[] { "1.29.17",
                "Text buttons (cities etc.): every new Tibia screenshot is read again by itself - moved or changed buttons on your action bar get their pictures in the right place without pressing anything (can be switched off on the Pictures page)." },
            new string[] { "1.29.16",
                "Music card: the text fills the card - short titles are shown bigger, long ones smaller (two lines at most), the artist uses the room that's left. The card keeps its size." },
            new string[] { "1.29.15",
                "Red frame on a slot waiting at 0:00 (e.g. Berserk Potion): when the timer runs out it now flashes big - a thick yellow / red frame for 3 seconds - and again every 30 seconds while it waits (adjustable, can be switched off).",
                "Clicking back into Tibia puts it in front of the TibiaTimers settings again - the timers no longer cover the settings window." },
            new string[] { "1.29.14",
                "Settings: on/off switches size themselves to their text - descriptions no longer overlap the titles or get cut off." },
            new string[] { "1.29.13",
                "Recording drive warning on the badge: \"DISK  42 GB  ~3 h\" when it's running full - while recording under about 4 hours left (red, flashes now and then), otherwise under about 24 hours of recording (or 100 GB)." },
            new string[] { "1.29.12",
                "LIVE / REC badge: can also show \"NOT REC\" while you're not recording - and flash red for 10 seconds every few minutes as a reminder (both optional, the flash interval is up to you)." },
            new string[] { "1.29.11",
                "Spawn cards show every booking and free time - they used to stop after 8 lines." },
            new string[] { "1.29.10",
                "Marapur buttons show The Moonsnow Magnolia." },
            new string[] { "1.29.9",
                "Opening the tray menu (or settings) while another program is in front no longer puts the timers / cards / pictures over that program.",
                "Automatic updates wait until Tibia isn't the active window, and \"What's new\" only opens then - nothing pops up while you play (\"Check for updates\" still works right away)." },
            new string[] { "1.29.8",
                "TibiaSnap can show your timers, cards and pictures in its screenshots (switch it on in TibiaSnap's tray menu)." },
            new string[] { "1.29.7",
                "Your MARA button is Marapur again (it had been renamed to Magnolia) and shows under Cities." },
            new string[] { "1.29.6",
                "Pictures page: every different button text has its own row (two different buttons with the same name no longer hide in one row), so each can be renamed on its own." },
            new string[] { "1.29.5",
                "\"Show while Tibia isn't the active window\": everything now stays right on top of Tibia only - a program you put over Tibia (Paint, a browser ...) covers it like it covers Tibia.",
                "Pictures page: recognized buttons are grouped into Cities, Elements, Bosses and your own names.",
                "TibiaWiki NPC and boss pictures lose their green name even when it lies across the figure (Yalahari, Timira ...)." },
            new string[] { "1.29.4",
                "Settings window fixed for Windows display scaling (125 / 150 % ...): nothing overlaps or gets cut off any more, everything lines up.",
                "Pages open at their top (no big empty space), and \"&\" shows as \"&\" again (\"Pictures & areas\", \"Look & sound\" ...)." },
            new string[] { "1.29.3",
                "Pictures the wiki refuses to send to your PC are fetched through wsrv.nl (a free picture service) as a last try - switch it off on the Pictures page if you don't want that." },
            new string[] { "1.29.2",
                "Quick timers open with Alt + T now (was Ctrl + Alt + T). Change it on the Hotkeys page." },
            new string[] { "1.29.1",
                "Settings: no empty section titles; the first two sections of a page start open." },
            new string[] { "1.29.0",
                "New, simpler settings window: a Home page with the important switches, the common actions and a tile for everything else.",
                "Fewer, clearer places: Timers (with behaviour and profiles), Quick timers, Bookings, Pictures & areas, Music - then Look & sound, Hotkeys, Streaming and App & help.",
                "Sections fold open and closed with one click (TibiaTimers remembers which you keep open), so pages aren't one long list any more.",
                "Tray menu (right click on the hourglass): \"Show while Tibia isn't the active window\" on / off." },
            new string[] { "1.28.2",
                "Button pictures are only redrawn when they actually change." },
            new string[] { "1.28.1",
                "Even lighter: the slot frames no longer redraw the whole Tibia area on every click (only the clicked frame flashes), the frame window only covers the frame lines, and timer boxes are only repositioned when they move." },
            new string[] { "1.28.0",
                "Much lighter on your PC while playing: pictures, button pictures and area markers are only redrawn when something actually changed, animations run at a steady 12 frames a second and only redraw the squares that move, and button pictures sit in a few small windows instead of one over all of Tibia.",
                "Pictures are loaded in the background - nothing waits for a picture any more (no hitch when switching characters)." },
            new string[] { "1.27.3",
                "Built in (no download needed): King Tibianus, Medusa, Eremo, Hellflayer, Draken Warmaster, Timira." },
            new string[] { "1.27.2",
                "NPC pictures from TibiaWiki (King Tibianus & co) lose the green name and health bar above them - just the figure, bigger, animated." },
            new string[] { "1.27.1",
                "Animated creatures move at about their normal speed again (no more hectic walking), still in step with the other animations." },
            new string[] { "1.27.0",
                "Area markers: press Alt + \"+\" in Tibia, drag a rectangle around any area, give it a name - the frame stays on Tibia (per profile).",
                "Hold Ctrl on a frame: drag to move it, Alt + drag to size it, right click for hide / name / colour / delete. All of them are also listed on the Pictures page." },
            new string[] { "1.26.2",
                "Pictures you add yourself (files, links, pasted) get their empty border cut off too, so they fill the button as big as the built-in ones." },
            new string[] { "1.26.1",
                "TibiaWiki pictures: when the wiki's server refuses a download, TibiaTimers tries a few more times - and no longer marks the name as \"no picture\" (it tries again later). Fixes The Moonsnow Magnolia, Medusa, King Tibianus & co not showing up." },
            new string[] { "1.26.0",
                "Pictures: switch the animation on / off per name (\"Moving\" in the table) and per own picture.",
                "Timer boxes and button pictures no longer come up over TibiaTimers' own windows while you use them." },
            new string[] { "1.25.9",
                "Pictures belong to the profile like everything else: each character / profile has its own pictures and text buttons. What you set up so far stays with Toza's profile." },
            new string[] { "1.25.8",
                "Pictures page: changing a name, text or picture in the table only updates that row - the page no longer jumps to the top." },
            new string[] { "1.25.7",
                "Fixed: 1.25.6 showed an error when opening the settings window." },
            new string[] { "1.25.6",
                "\"Show timers when Tibia isn't the active window\": timers, cards and pictures hide while another program covers Tibia (they still show when Tibia is visible, e.g. on another screen).",
                "Settings pages stay where you scrolled to when something on them changes." },
            new string[] { "1.25.5",
                "Animated pictures move in sync - all start and end together - and skip their empty moments, so they never vanish." },
            new string[] { "1.25.4",
                "Animated pictures: fire, ice, energy and every other moving TibiaWiki picture (or GIF of yours) moves on the buttons and your own pictures. Switch it off on the Pictures page (\"Animated pictures\")." },
            new string[] { "1.25.3",
                "Pictures page: click a column title to sort the table (the order is kept); no extra scroll bar inside the table any more - the page scrolls." },
            new string[] { "1.25.2",
                "Pictures: when a website refuses a download, TibiaTimers says so and how to get the picture in anyway (Copy image + Paste picture)." },
            new string[] { "1.25.1",
                "Magnolia buttons show The Moonsnow Magnolia." },
            new string[] { "1.25.0",
                "Element buttons get TibiaWiki's element pictures instead of runes: the fireball for Fire, the ice burst, energy spark, death skull, green earth effect, holy effect, and the life / mana drain icons.",
                "Animated pictures show their fullest moment instead of the first (often empty) frame.",
                "TibiaWiki pictures that wouldn't download on your PC (refused by the wiki's server) now come through - typing \"Draken Warmaster\" or pasting a wiki picture link works." },
            new string[] { "1.24.9",
                "Pictures page: the text buttons are in one table now - opens and scrolls without lag, and the text field is wide enough." },
            new string[] { "1.24.8",
                "Pictures page scrolls smoothly: thumbnails are made once, and the not-recognized buttons are folded away until you open them.",
                "Looks for updates every hour instead of every 3 hours." },
            new string[] { "1.24.7",
                "Pictures on text buttons are drawn in one window instead of one per button - much less work for Windows (TibiaTimers could hang for seconds)." },
            new string[] { "1.24.6",
                "Less work while TibiaTimers' own windows are in front.",
                "When TibiaTimers hangs, lag.log now notes what it was doing (to find the Pictures page lag)." },
            new string[] { "1.24.5",
                "Pictures: paste a link straight from TibiaWiki (or any picture link) - it's downloaded and kept. Also: paste a copied picture, drop a file, or type a TibiaWiki name.",
                "Magnolia and Mitmah Vanguard buttons are recognized.",
                "Pictures page and finding text buttons are quicker; the list no longer changes when you scroll over it with the mouse wheel." },
            new string[] { "1.24.4",
                "Pictures on text buttons: switch the text under the picture on / off per name, and type your own text (e.g. KAZ instead of KAZORDOON).",
                "Long texts get smaller so they fit the button." },
            new string[] { "1.24.3",
                "Pictures page: \"Find text buttons\" and \"Add a picture\" are right at the top.",
                "The page list on the left scrolls when the window is small." },
            new string[] { "1.24.2",
                "TibiaTimers' own windows (settings, spawn search, quick timer, messages) are no longer covered by the booking cards, boxes and pictures while you use them." },
            new string[] { "1.24.1",
                "Yalahar buttons get their picture too." },
            new string[] { "1.24.0",
                "New Pictures page: put your own pictures on top of Tibia - Ctrl + drag moves them, Alt + drag resizes, Ctrl + Shift + drag moves a whole group, Ctrl + right click for a menu. Size and position are remembered.",
                "Pictures on text buttons: action bar buttons that only show text (cities like VENO / Yala / THAIS, elements like FIRE / ICE, bosses ...) are found on your Tibia screenshot and get a picture on top.",
                "Known cities, elements and some bosses are recognized by themselves with a fitting picture; name the others once. Change any picture - it changes on every button with that name." },
            new string[] { "1.23.8",
                "TibiaTimers' window, the spawn window and the quick timer window open where - and as big as - they were last time.",
                "Slot frames (e.g. the red Berserk frame) stay underneath the booking cards and other boxes instead of covering them." },
            new string[] { "1.23.7",
                "Alt + O (in Tibia) hides / shows your own booking cards (change the keys on the Hotkeys page)." },
            new string[] { "1.23.6",
                "The spawn window and the quick timer window come to the front with the cursor already in the search / input box - just start typing." },
            new string[] { "1.23.5",
                "Spawn cards and the spawn window show the day like the Bestiary: free times in green between the bookings (\"13:00-18:24 free 5 h 24 min\"), a line per day, how long each booking is / has left." },
            new string[] { "1.23.4",
                "Spawn cards get their own see-through setting (Bookings page)." },
            new string[] { "1.23.3",
                "Quick timers, raid boxes, stopwatches and spawn cards stay through updates and restarts (where you put them).",
                "Bookings of a spawn: \"Book on TibiaLoot\" opens that spawn's page in your browser." },
            new string[] { "1.23.2",
                "Bookings of a spawn: the window lists every spawn of the board right away (scroll through them), filters while you type and shows if each is free or taken.",
                "Click a spawn for its bookings - names in green / red with level and vocation, like on the booking cards." },
            new string[] { "1.23.1",
                "Spawn cards: hide / show them with Alt + B now.",
                "Spawn cards look like the booking cards: names green when online / red when offline, with level and vocation in its colour." },
            new string[] { "1.23.0",
                "Quick timers now open with Ctrl + Alt + T.",
                "New: Ctrl + Alt + B finds the bookings of any spawn on your TibiaLoot board - \"Show on screen\" puts them on a card (updated every minute, with the spawn's creatures).",
                "New: Ctrl + B (in Tibia) hides / shows those spawn cards, for a quick look now and then.",
                "New Hotkeys page: change all three key combinations." },
            new string[] { "1.22.4",
                "The red \"waiting at 0:00\" frame can blink (Look page)." },
            new string[] { "1.22.3",
                "Quick timers: the Ctrl + Alt + R window opens where you had it last.",
                "Quick timers: the picture can be a link (e.g. imgur) or a picture dropped onto the field (file or straight out of the browser)." },
            new string[] { "1.22.2",
                "Running timers (e.g. Berserk Potion) keep going through updates and restarts instead of starting over." },
            new string[] { "1.22.1",
                "Booking cards, the music card and quick timers grow away from the corner they sit in: at the bottom they grow upwards, on the right to the left - the corner you put them in stays where it is." },
            new string[] { "1.22.0",
                "New: Ctrl + Alt + R opens quick timers - paste a raid message, set your own timer (\"15m\", \"1 hour\", ...) or start a stopwatch.",
                "Raid messages are recognised (TibiaWiki timings): the box counts down to the next message and to the last wave / boss, with the creatures' pictures and where it is.",
                "Own timers and stopwatches can have a reason and a picture. New boxes appear where you put the last one (Ctrl + drag); Ctrl + right click closes one.",
                "Quick timers page: pick what the boxes show." },
            new string[] { "1.21.2",
                "Slot frames: slots of the same item right next to or under each other get one shared frame.",
                "Clicks near your slots are written to input.log (settings folder), to find out why a slot doesn't start its timer." },
            new string[] { "1.21.1",
                "Timers, booking cards, the music card and slot frames hide while you're not logged in (Tibia's window is then just called \"Tibia\")." },
            new string[] { "1.21.0",
                "Booked spawns: \"Always show the bookings of\" - pick characters whose bookings you see whoever you're logged in with (their name is on the card)." },
            new string[] { "1.20.8",
                "The red \"waiting at 0:00\" frame is just the frame - no name under it." },
            new string[] { "1.20.7",
                "Red \"waiting at 0:00\" frame also on switched-off slots (the ones that only feed trackers)." },
            new string[] { "1.20.6",
                "Slot frames can be shown without the names under them.",
                "New: red frame on the action bar slot while its timer waits at 0:00 (Look page)." },
            new string[] { "1.20.5",
                "Small improvements." },
            new string[] { "1.20.4",
                "Small improvements." },
            new string[] { "1.20.3",
                "Uses the new TibiaData API v5 for who's online, levels, vocations and name changes (v4 stops working on 31 December 2026)." },
            new string[] { "1.20.2",
                "Toza uses Last Goordito's profile right away, without having to ask tibia.com first." },
            new string[] { "1.20.1",
                "Name changes are also picked up when you were already logged in on the renamed character." },
            new string[] { "1.20.0",
                "Name changes: when a character got renamed (e.g. Last Goordito -> Toza), it keeps its profile with all timers and settings - TibiaTimers sees the old name on tibia.com by itself.",
                "Booked spawns: bookings and exp still made under the old name count for the renamed character." },
            new string[] { "1.19.8",
                "Music: the card disappears while the music is paused (can be switched back on in Music)." },
            new string[] { "1.19.7",
                "Music: the card keeps exactly the same size for every song - long titles use two lines and get a smaller font when needed." },
            new string[] { "1.19.6",
                "Music: time played and time left now tick at the same moment." },
            new string[] { "1.19.5",
                "Music: bigger music note when it's picked instead of the cover." },
            new string[] { "1.19.4",
                "Music: switch each part on or off - time played, time left, song length, progress bar - and pick cover, a music note or no picture." },
            new string[] { "1.19.3",
                "Music: the card always keeps the same width, and long song titles continue on a second line." },
            new string[] { "1.19.2",
                "Booked spawns: \"Before\" / \"After\" only count people right before / after you (within 60 minutes, adjustable).",
                "Booked spawns: when nobody comes right after you, the card says \"Free after you until 08:15\" instead (can be switched off)." },
            new string[] { "1.19.1",
                "Booked spawns: \"After\" shows when that person starts (\"After 20:00: Name\"), \"Before\" when they stop - so someone hours later doesn't look like they're right behind you." },
            new string[] { "1.19.0",
                "New: Music page - a \"now playing\" card on top of Tibia with Spotify's cover, song, artist, a progress bar and the time left (read from Windows' own media controls, no Spotify login).",
                "The music card can be moved (Ctrl + drag), resized (Alt + drag) and made see-through like the other cards." },
            new string[] { "1.18.8",
                "Booked spawns: new or moved bookings show up within a minute and are no longer held back while exp, pictures or who's before / after you are still being looked up." },
            new string[] { "1.18.7",
                "Runs lighter: box sizes are worked out once instead of many times a second, and TibiaTimers gives Tibia priority for the CPU.",
                "Slow moments of TibiaTimers itself are written to lag.log in its settings folder, so lag can be traced." },
            new string[] { "1.18.6",
                "Booked spawns: \"before\" and \"after\" each have their own switches and minutes, including separate \"last online\" times." },
            new string[] { "1.18.5",
                "Booked spawns: choose when \"before\" shows up (only while they're offline, only in the last hour before your hunt - both adjustable).",
                "Booked spawns: choose when \"after\" shows up (only in the last 30 minutes of your hunt, optionally only while they're online).",
                "Booked spawns: \"last online\" only shows in the last 30 minutes before it matters (adjustable, 0 = always)." },
            new string[] { "1.18.4",
                "Booked spawns: exp in the spawn also counts reservations TibiaLoot lists under a slightly different name." },
            new string[] { "1.18.3",
                "Booked spawns: exp in the spawn can now cover 7 days, 30 days, 3 months, 1 year or everything TibiaLoot has, and only shows your exp (no exp/h)." },
            new string[] { "1.18.2",
                "Booked spawns: the line under \"After:\" shows level and vocation (\"650 Elite Knight\") when they're online, and level, vocation and last online time when they're not.",
                "Booked spawns: cards are wide enough again - names and vocations aren't cut off any more." },
            new string[] { "1.18.1",
                "Booked spawns: creature pictures are found for more spawns (e.g. Norcferatu West), prison keys left out." },
            new string[] { "1.18.0",
                "Booked spawns: new option \"Your exp in that spawn\" - shows how much exp you made there (and exp/h) from TibiaLoot, for the last 24 hours, 7 days or 30 days.",
                "Booked spawns: new option \"Creature pictures on the left\" - the spawn's creatures under each other, as many as fit next to the text." },
            new string[] { "1.17.11",
                "Booked spawns: cards without picture, and just \"0:33:08 left\" instead of \"now \u00B7 0:33:08 left\"." },
            new string[] { "1.17.10",
                "Booked spawns: small creature picture right next to the spawn name, cards no longer get wider or taller for it." },
            new string[] { "1.17.9",
                "Booked spawns: cards are narrower - only the lines next to the picture leave room for it." },
            new string[] { "1.17.8",
                "Booked spawns: the creature picture sits in the bottom-right corner, the text starts at the left - more compact." },
            new string[] { "1.17.7",
                "Smoother: the booked-spawn cards are only updated when something changes (they were redrawn ~66 times a second)." },
            new string[] { "1.17.6",
                "Booked spawns: optional blink and / or sound when the person before or after you logs in or out (Bookings page > Alerts)." },
            new string[] { "1.17.5",
                "Booked spawns: shorter 'Before:' / 'After:' lines - just the name (level + vocation), and 'last online 18:20' underneath." },
            new string[] { "1.17.4",
                "Small improvements." },
            new string[] { "1.17.3",
                "Booked spawns: 'Before' / 'After' line up with the spawn name and time, and 'last online' has its own line below." },
            new string[] { "1.17.2",
                "Booked spawns: if looking up a player's level / vocation fails, it's tried again after 10 minutes." },
            new string[] { "1.17.1",
                "Booked spawns: text isn't cut off any more (sizes follow your Windows scaling), hold Alt and drag to make the cards bigger / smaller, and own see-through setting on the Bookings page." },
            new string[] { "1.17.0",
                "Booked spawns: optionally also show who has your spawn right before and after you - with online (green) / offline (red), level + vocation in its colour and when they were last online, like Tibia Bestiary.",
                "Booked spawns: sound alerts when a booking starts, a few minutes before it ends and when it ends, the card blinks, and an optional h:mm:ss countdown." },
            new string[] { "1.16.1",
                "Booked spawns now come straight from TibiaLoot for the character you're playing (checked every 3 minutes and right when you switch character) - Tibia Bestiary doesn't need to be open." },
            new string[] { "1.16.0",
                "New: your booked spawns from Tibia Bestiary on top of Tibia - picture, spawn name and your booking time (now / in ...). Switch it on in the new Bookings page. Hold Ctrl and drag it where you want it." },
            new string[] { "1.15.7",
                "Bug fixes." },
            new string[] { "1.15.6",
                "Bug fixes." },
            new string[] { "1.15.5",
                "Bug fixes." },
            new string[] { "1.15.4",
                "Smoother, bug fixes." },
            new string[] { "1.15.3",
                "Bug fixes." },
            new string[] { "1.15.2",
                "Bug fixes." },
            new string[] { "1.15.1",
                "Bug fixes." },
            new string[] { "1.15.0",
                "Small improvements." },
            new string[] { "1.14.1",
                "New characters now get a fresh, EMPTY profile to set up (not a copy of your timers - sorry about that).",
                "Once after this update you're asked which characters should keep the copied timers; the others are emptied.",
                "Profiles page: 'Empty current' button to clear a profile." },
            new string[] { "1.14.0",
                "Profiles per character really work now: the first time you play a character it gets its own profile (a copy of the current one), and TibiaTimers switches to it whenever you play that character.",
                "Pick another profile while playing a character and that character keeps using it - several characters can share one profile.",
                "The Profiles page shows which characters use which profile. Renaming / deleting a profile also takes its docks along." },
            new string[] { "1.13.3",
                "Fixed: the see-through slider (Appearance > Visibility) now really works and changes the timers live while you drag it. It now goes down to 10%." },
            new string[] { "1.13.2",
                "Built-in TibiaWiki pictures for Rotworm Stew and the other special dishes and cupcakes." },
            new string[] { "1.13.1",
                "Track a spell / item now knows everything on your slots and everything TibiaTimers has recognized (e.g. Rotworm Stew): it's suggested while typing and the tracker takes the time and picture from your slot." },
            new string[] { "1.13.0",
                "The draining colour no longer runs out underneath the picture - you can always see how much is left.",
                "New in Appearance: picture shape - Square, Round (TibiaTimers' own round version with a ring in your bar colour) or Small." },
            new string[] { "1.12.1",
                "Bar running out towards the right now mirrors the whole box: the picture sits on the right and the time on the left." },
            new string[] { "1.12.0",
                "New in Appearance: choose which way the countdown bar runs out - towards the left (as before) or towards the right." },
            new string[] { "1.11.1",
                "Docked timers are all the same size now - a spell with a long cooldown (e.g. 1:00:00) no longer makes its box wider than the rest.",
                "Resizing a docked timer (Alt + drag) resizes the whole column live while you drag, not only after you let go." },
            new string[] { "1.11.0",
                "Your own cooldown times: if an upgrade or equipment changes a cooldown, set it with the clock button in the Timers list or Ctrl + right-click a timer > 'Change cooldown time...'. It's used everywhere: slots, multi actions and trackers. Empty = back to normal.",
                "Trackers have an on/off switch now, separate from 'always on screen' (the pin button). Switched off = no box at all until you switch it on." },
            new string[] { "1.10.0",
                "Sound on/off for each timer: Ctrl + right-click a timer box > 'Sound for this timer', or the speaker button in the Timers list.",
                "Timers page redesigned: clean cards with the picture, name and small tags (time, hotkey like SF7, spell/item), icon buttons for sound / test / edit / delete and an on/off switch. Long text is cut neatly instead of running into the buttons; multi actions show each action with its picture." },
            new string[] { "1.9.5",
                "Salvation picture added; pictures are now kept with the source code, so they can't go missing again when TibiaWiki is slow." },
            new string[] { "1.9.4",
                "Every spell and item in the list now has its TibiaWiki picture built in. Removed three spells from the list that don't exist in Tibia." },
            new string[] { "1.9.3",
                "More built-in pictures: spells whose TibiaWiki picture has an unusual file name are found too." },
            new string[] { "1.9.2",
                "Fixed missing built-in pictures (e.g. Fierce Berserk / exori gran): TibiaWiki was briefly overloaded while they were collected. Now it retries and also finds pictures stored under other file names." },
            new string[] { "1.9.1",
                "Trackers now also work with slots you switched off: a switched-off slot shows no box of its own, but using it still counts for your tracked spells (and for multi-action cooldowns).",
                "No more downloading pictures again and again: the built-in pictures count, and names TibiaWiki has no picture for are remembered." },
            new string[] { "1.9.0",
                "New: track a spell or item. Timers page > 'Track a spell / item', type e.g. 'exori gran ico'. A box stays on screen showing its cooldown, and 0:00 when it's ready.",
                "It counts down whenever you use that spell/item through any slot, hotkey or multi action you set up - also when it was the 2nd or 3rd action of a multi action.",
                "Ctrl + right-click a tracker: 'Always show' on/off (off = only while on cooldown), remove, duplicate. Ctrl + drag to move, it docks like the other timers." },
            new string[] { "1.8.5",
                "New: on/off switch at the end of every timer in the Timers list. Switched-off timers are kept with all their settings but ignore clicks and keys until you switch them on again." },
            new string[] { "1.8.4",
                "Fixed for real: the Ctrl + right-click menu on a timer works now. Opening it took the focus from Tibia, so the timers vanished and the click on 'Keep showing at 0:00' (and Pause, Stop, ...) could get lost.",
                "New switch in Behaviour: 'Keep every timer at 0:00 until used again'.",
                "After using the menu you're back in Tibia right away." },
            new string[] { "1.8.3",
                "Fixed: 'Keep showing at 0:00 as a reminder' (Ctrl + right-click on a timer) did nothing for multi-action timers - it now works on every timer box and is remembered." },
            new string[] { "1.8.2",
                "TibiaWiki pictures are now built into TibiaTimers: every spell, potion, rune and timed item has its clean picture without background - nothing to download, works right away.",
                "Multi actions: the action timers now sit in a tidy column below each other (also after you moved them), without gaps, all the same size, each with its own picture.",
                "Failed picture downloads are written to icons\\wiki.log." },
            new string[] { "1.8.1",
                "TibiaWiki pictures really download now: asks the wiki for the exact file link instead of guessing redirects, and finds the page even if the name's upper/lower case or wording is a bit off.",
                "If TibiaWiki really has no picture, the slot picture is cleaned up: grey slot background and the item count (e.g. 167) are removed.",
                "Pictures are downloaded for all timers on start, and the boxes update right away." },
            new string[] { "1.8.0",
                "Multi actions: TibiaTimers spots Tibia's multi-action buttons (the orange symbol top-left). Add up to 3 actions in Tibia's order - every press starts the timer of the first one that isn't on cooldown (own + group cooldowns, like Tibia), shown below each other.",
                "Spell & item database from TibiaWiki: all spells with cooldowns and group cooldowns (+ spell words like 'exori gran'), runes and timed items - type a name or words and it fills in the time.",
                "Find all slots: finds every slot on the screenshot, recognizes spells / runes / items, reads the hotkeys and spots multi actions - in one click.",
                "Docking: drag a timer close above/below another one and they snap into a column with the same size. Ctrl+drag moves the whole column, Ctrl+Shift+drag pulls one out, Alt+drag resizes all of them.",
                "Fixed: TibiaWiki pictures didn't download (the draining bar showed the grey slot picture).",
                "Check for updates is back in the tray." },
            new string[] { "1.7.0",
                "New style: compact box with countdown bar - the coloured bar drains towards black as time runs out.",
                "Pick your own bar colour (Appearance).",
                "TibiaWiki pictures: clean item/spell pictures without the grey slot background, downloaded automatically.",
                "TibiaWiki lookup in the timer window: fills in the duration / cooldown and the type (item or spell)." },
            new string[] { "1.6.0",
                "New TibiaTimers window with everything in one place: Timers, Appearance (with live preview), Behaviour, Sounds, Profiles, App & updates, How to use. Double-click the tray icon to open it.",
                "The tray menu is short again: open the window, hide all timers, stop all timers, exit.",
                "The window shows if Tibia is found and the last click/key TibiaTimers noticed - handy to check your hotkeys.",
                "Closing the setup window now saves your changes (no more lost hotkeys).",
                "Loot Split removed." },
            new string[] { "1.5.0",
                "Sounds: pick a Windows sound or your own .wav/.mp3 for each timer, plus an optional warning sound X seconds before it ends. Volume in the tray.",
                "Key-only timers: timers without a slot that start when you press their key (tray > Timers).",
                "Timers window: see, edit, delete and test-start all your timers.",
                "Ctrl + right-click a timer: Pause / Resume.",
                "Appearance: compact box or countdown bar, show icon / name, visibility.",
                "Hide all timers: tray switch + a hotkey you choose.",
                "Loot Split: paste Tibia's Party Hunt Analyser, see who pays whom with ready-to-copy transfer commands, damage/healing stats and a saved history." },
            new string[] { "1.4.0",
                "Hotkeys are read from the screenshot: the F7 / SF7 (Shift) / CF10 (Ctrl) / PgUp label in a slot's top-right corner is set as that slot's key automatically.",
                "Opening setup fills in the hotkey for every slot that doesn't have one yet. 'Read hotkeys' in setup re-reads all of them (e.g. after you changed hotkeys in Tibia)." },
            new string[] { "1.3.1",
                "New: tray > How to use - a short overview of every function." },
            new string[] { "1.3.0",
                "Slots with the same item now share one timer: using Berserk Potion from any slot resets the Berserk timer that's already running.",
                "Hold Ctrl and right-click a timer for more: duplicate it (an extra box you can put anywhere), remove a box, stop the timer, or keep it showing at 0:00 as a reminder until you use the item again.",
                "Both options are also in the slot window in setup." },
            new string[] { "1.2.0",
                "Move timers anytime: hold Ctrl and drag a timer.",
                "Resize timers: hold Alt and drag a timer (right/down = bigger, left/up = smaller).",
                "Positions and sizes are saved the moment you let go.",
                "Profiles (tray > Profile): separate slots + timer positions, e.g. one per character. If a profile has the same name as the character you're logged in with, TibiaTimers switches to it by itself." },
            new string[] { "1.1.0",
                "Auto-detect is much stricter: no more wrong matches on other potions or greyed-out slots. It only runs when you press the button now.",
                "New: Item or Spell type for each timer, and tray switches to show only item timers or only spell timers.",
                "New: hide short timers (tray > Only show timers of at least...).",
                "New: tray > Show slot outlines - shows exactly where TibiaTimers thinks your slots are, and they flash green when a click or key is noticed. Shown for a few seconds after setup too.",
                "If your Tibia window is scaled (e.g. Windows display scaling) the slots now scale with it." },
            new string[] { "1.0.0",
                "First version: mark your action-bar slots on a Tibia screenshot, and clicking them (or pressing their key) starts a timer next to the slot.",
                "Timers are click-through and can be moved (tray > Move timers).",
                "Items you name are remembered and recognized on new screenshots (Auto-detect).",
                "Updates itself from GitHub." },
        };

        // all changes newer than 'from' (or just the newest version if from is null)
        public static string TextSince(Version from)
        {
            StringBuilder sb = new StringBuilder();
            Version fromN = from == null ? null : Updater.Normalize(from);
            foreach (string[] e in Entries)
            {
                Version v = Updater.Normalize(new Version(e[0]));
                if (fromN != null && v <= fromN) continue;
                sb.Append("v").Append(e[0]).Append("\r\n");
                for (int i = 1; i < e.Length; i++) sb.Append("  \u2022 ").Append(e[i]).Append("\r\n");
                sb.Append("\r\n");
                if (fromN == null) break;
            }
            return sb.ToString().TrimEnd();
        }

        public static string All()
        {
            return TextSince(new Version(0, 0));
        }
    }

    static class Help
    {
        public const string Text =
            "SETUP\r\n" +
            "  \u2022 Double-click the tray icon: opens your latest Tibia screenshot.\r\n" +
            "  \u2022 Drag a box around a slot, pick name + duration + Item/Spell, Save.\r\n" +
            "  \u2022 Click a box to edit it, right-click a box to delete it.\r\n" +
            "  \u2022 Auto-detect known items: finds items you've named before.\r\n" +
            "  \u2022 Hotkeys: the F7 / SF7 / CF10 label on a slot is read automatically,\r\n" +
            "    so pressing that key in Tibia starts the timer too.\r\n" +
            "  \u2022 Read hotkeys: re-reads all labels (after changing hotkeys in Tibia).\r\n" +
            "\r\n" +
            "  \u2022 Find all slots: finds every slot, recognizes spells / runes / items,\r\n" +
            "    reads hotkeys and spots multi actions - all in one click.\r\n" +
            "\r\n" +
            "MULTI ACTIONS (orange symbol top-left of a slot)\r\n" +
            "  \u2022 Click the slot in setup and add up to 3 actions in Tibia's order.\r\n" +
            "  \u2022 Each press starts the first action that isn't on cooldown (own and\r\n" +
            "    group cooldowns, like Tibia). Their timers show below each other.\r\n" +
            "  \u2022 Type a spell name or its words (exori gran) - the cooldown fills in.\r\n" +
            "\r\n" +
            "IN GAME\r\n" +
            "  \u2022 Click a slot (or press its key): the timer starts next to it.\r\n" +
            "  \u2022 Same item name = same timer: using it from any slot resets it.\r\n" +
            "  \u2022 Orange = last 30 seconds. Red + sound = time's up.\r\n" +
            "\r\n" +
            "TIMER BOXES (hold the key, then use the mouse)\r\n" +
            "  \u2022 Drag: hold Ctrl and drag a timer to move it.\r\n" +
            "  \u2022 Resize: hold Alt and drag a timer (right/down = bigger).\r\n" +
            "  \u2022 Ctrl + right-click a timer:\r\n" +
            "      Duplicate - extra copy of that timer, put it anywhere.\r\n" +
            "      Remove - delete that box (or hide the one next to the slot).\r\n" +
            "      Keep showing - stays red at 0:00 until you use it again.\r\n" +
            "      Stop - ends the timer now.\r\n" +
            "  \u2022 Dock: drop a timer close above/below another one - they snap into a\r\n" +
            "    column with the same size. Ctrl+drag moves the column,\r\n" +
            "    Ctrl+Shift+drag pulls one out, Alt+drag resizes the whole column.\r\n" +
            "  \u2022 Positions and sizes save automatically.\r\n" +
            "\r\n" +
            "SOUNDS & MORE (Timers > Edit)\r\n" +
            "  \u2022 Each timer: Windows sound or your own .wav/.mp3 at 0:00, plus an\r\n" +
            "    optional warning sound X seconds before the end. Volume in the tray.\r\n" +
            "  \u2022 Key-only timers: no slot needed, they start when you press their key.\r\n" +
            "  \u2022 Test (\u25B6) to try a timer.\r\n" +
            "  \u2022 Ctrl + right-click a running timer: Pause / Resume.\r\n" +
            "\r\n" +
            "TIBIATIMERS WINDOW (double-click the tray icon)\r\n" +
            "  \u2022 Timers: set up slots, add key-only timers, edit / test / delete.\r\n" +
            "  \u2022 Appearance: compact box or countdown bar, icon, name, visibility.\r\n" +
            "  \u2022 Behaviour: item / spell timers, minimum length, hide all (+ hotkey),\r\n" +
            "    slot outlines, move / reset / stop timers.\r\n" +
            "  \u2022 Sounds: on/off and volume. Profiles: one setup per character.\r\n" +
            "  \u2022 The top right shows if Tibia is found and the last click/key noticed.\r\n" +
            "  \u2022 Check for updates / What's new (it also updates by itself).";
    }

    static class Program
    {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("shcore.dll")] static extern int SetProcessDpiAwareness(int value);

        [STAThread]
        static void Main(string[] args)
        {
            // never compete with Tibia for the CPU
            try { System.Diagnostics.Process.GetCurrentProcess().PriorityClass = System.Diagnostics.ProcessPriorityClass.BelowNormal; } catch { }
            try { SetProcessDpiAwareness(2); }
            catch { try { SetProcessDPIAware(); } catch { } }

            int ai = Array.IndexOf(args, "--after-update");
            bool afterUpdate = ai >= 0;
            Version updatedFrom = null;
            if (afterUpdate && ai + 1 < args.Length)
            {
                Version v;
                if (Version.TryParse(args[ai + 1], out v)) updatedFrom = v;
            }

            bool created;
            using (Mutex m = new Mutex(true, "TibiaTimers_SingleInstance", out created))
            {
                if (!created)
                {
                    bool got = false;
                    if (afterUpdate)
                    {
                        try { got = m.WaitOne(15000); }
                        catch (AbandonedMutexException) { got = true; }
                    }
                    if (!got)
                    {
                        MessageBox.Show("TibiaTimers is already running (look in your tray).", "TibiaTimers");
                        return;
                    }
                }
                Updater.CleanupOld();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new App(afterUpdate, updatedFrom));
            }
        }

        public static string VersionText
        {
            get
            {
                Version v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                return v.Major + "." + v.Minor + "." + v.Build;
            }
        }
    }

    static class Updater
    {
        public const string Repo = "AlexFrr/TibiaTimers";

        public static Version Current
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().GetName().Version; }
        }

        public static string CurrentText
        {
            get { Version v = Current; return v.Major + "." + v.Minor + "." + v.Build; }
        }

        static string ExePath { get { return Application.ExecutablePath; } }

        public static void CleanupOld()
        {
            string old = ExePath + ".old";
            for (int i = 0; i < 10 && File.Exists(old); i++)
            {
                try { File.Delete(old); }
                catch { Thread.Sleep(300); }
            }
        }

        public static Version Normalize(Version v)
        {
            return new Version(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));
        }

        public static bool TryGetNewer(out Version newVersion, out string url)
        {
            newVersion = null;
            url = null;

            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
            string json;
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "TibiaTimers-Updater");
                wc.Headers.Add("Accept", "application/vnd.github+json");
                json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
            }

            Match tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+){1,3})\"");
            Match asset = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*/TibiaTimers\\.exe)\"", RegexOptions.IgnoreCase);
            if (!tag.Success || !asset.Success) return false;

            Version latest = Normalize(new Version(tag.Groups[1].Value));
            if (latest <= Normalize(Current)) return false;

            newVersion = latest;
            url = asset.Groups[1].Value;
            return true;
        }

        // Downloads the new exe, swaps it in and starts it. Caller exits the app after.
        public static void DownloadAndSwap(string url)
        {
            string exe = ExePath;
            string tmp = exe + ".new";
            string old = exe + ".old";

            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "TibiaTimers-Updater");
                wc.DownloadFile(url, tmp);
            }

            byte[] head = new byte[2];
            long len;
            using (FileStream fs = File.OpenRead(tmp))
            {
                len = fs.Length;
                fs.Read(head, 0, 2);
            }
            if (len < 10000 || head[0] != 'M' || head[1] != 'Z')
            {
                File.Delete(tmp);
                throw new Exception("downloaded file doesn't look like TibiaTimers.exe");
            }

            if (File.Exists(old)) File.Delete(old);
            File.Move(exe, old);      // Windows allows renaming a running exe
            try { File.Move(tmp, exe); }
            catch { File.Move(old, exe); throw; }

            Process.Start(exe, "--after-update " + CurrentText);
        }
    }

    class WhatsNewForm : Form
    {
        public WhatsNewForm(string title, string text)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 10f);
            ClientSize = new Size(520, 340);

            TextBox box = new TextBox();
            box.Multiline = true;
            box.ReadOnly = true;
            box.ScrollBars = ScrollBars.Vertical;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = SystemColors.Window;
            box.Text = text;
            box.Dock = DockStyle.Fill;

            Panel inner = new Panel();
            inner.Dock = DockStyle.Fill;
            inner.Padding = new Padding(14);
            inner.BackColor = SystemColors.Window;
            inner.Controls.Add(box);

            Button ok = new Button();
            ok.Text = "Nice";
            ok.Width = 100;
            ok.Height = 32;
            ok.DialogResult = DialogResult.OK;
            ok.Click += (s, e) => Close();

            FlowLayoutPanel bottom = new FlowLayoutPanel();
            bottom.Dock = DockStyle.Bottom;
            bottom.FlowDirection = FlowDirection.RightToLeft;
            bottom.Height = 48;
            bottom.Padding = new Padding(8);
            bottom.Controls.Add(ok);

            Controls.Add(inner);
            Controls.Add(bottom);
            AcceptButton = ok;
            Shown += (s, e) => { box.SelectionLength = 0; ok.Focus(); };
        }
    }

    // ======================================================================
    // A marked action-bar slot
    // ======================================================================
    class Zone
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "Timer";
        public int Seconds = 600;
        public int X, Y, W, H;            // in the setup screenshot (= Tibia's game area back then)
        public int RefW, RefH;            // size of that screenshot
        public bool AnchorRight, AnchorBottom; // stick to the nearest window edges if Tibia's size changes
        public bool OnClick = true;
        public Keys Key = Keys.None, Mods = Keys.None;
        public bool Restart = true;       // clicking again restarts the timer
        public bool CustomPos;            // timer was dragged somewhere
        public int OffX, OffY;            // ...relative to the slot
        public string Icon = "";          // file in the icons folder
        public string Kind = "item";      // item | spell
        public int BoxH = 0;              // timer box height in pixels (0 = same as the slot)
        public bool KeepAtZero = false;   // stay at 0:00 as a reminder until used again
        public bool HideBox = false;      // no box next to the slot (only copies)
        public string Sound = "";         // "" default, "none", "builtin:X" or a file
        public int WarnSec = 0;           // warn this many seconds before the end (0 = off)
        public string WarnSound = "builtin:Asterisk";
        public bool KeyOnly = false;      // no slot: started only by its key
        public bool Multi = false;        // Tibia multi-action button
        public bool Disabled = false;     // switched off in the timers list: kept, but ignored
        public string Actions = "";       // up to 3: "name~seconds~kind|..." (priority order)

        // set on the per-action helper zones of a multi action (not saved)
        public Zone Parent;
        public int StackIndex;   // place in the slot's action list
        public int ShownIndex;   // place in the column right now (only the running ones, no gaps)

        public class MultiAction { public string Name; public int Seconds; public bool IsSpell; }

        public List<MultiAction> ActionList
        {
            get
            {
                List<MultiAction> l = new List<MultiAction>();
                foreach (string part in (Actions ?? "").Split('|'))
                {
                    string[] f = part.Split('~');
                    int sec;
                    if (f.Length < 2 || f[0].Trim().Length == 0 || !int.TryParse(f[1], out sec)) continue;
                    MultiAction a = new MultiAction();
                    a.Name = f[0].Trim(); a.Seconds = Math.Max(1, sec); a.IsSpell = f.Length > 2 && f[2] == "spell";
                    l.Add(a);
                }
                return l;
            }
        }

        public static string JoinActions(List<MultiAction> l)
        {
            List<string> parts = new List<string>();
            foreach (MultiAction a in l)
                parts.Add(a.Name.Replace("|", " ").Replace("~", " ") + "~" + a.Seconds + "~" + (a.IsSpell ? "spell" : "item"));
            return string.Join("|", parts.ToArray());
        }

        public string ItemKey { get { return (Name ?? "").Trim().ToLowerInvariant(); } }

        public bool IsSpell { get { return Kind == "spell"; } }

        public Rectangle RectIn(Size client)
        {
            if (client.Width == RefW && client.Height == RefH) return new Rectangle(X, Y, W, H);
            double sx = (double)client.Width / RefW, sy = (double)client.Height / RefH;
            if (Math.Abs(sx - sy) < 0.015 && Math.Abs(sx - 1) > 0.05)
            {
                // same shape, just bigger/smaller (display scaling): scale everything
                return new Rectangle((int)Math.Round(X * sx), (int)Math.Round(Y * sy),
                                     (int)Math.Round(W * sx), (int)Math.Round(H * sy));
            }
            // window size changed: stick to the nearest edges
            int x = AnchorRight ? client.Width - (RefW - X) : X;
            int y = AnchorBottom ? client.Height - (RefH - Y) : Y;
            return new Rectangle(x, y, W, H);
        }

        public string KeyName
        {
            get { return Key == Keys.None ? "none" : new KeysConverter().ConvertToString(Key | Mods); }
        }

        public static string TimeText(int seconds)
        {
            if (seconds >= 3600) return (seconds / 3600) + ":" + ((seconds / 60) % 60).ToString("00") + ":" + (seconds % 60).ToString("00");
            return (seconds / 60) + ":" + (seconds % 60).ToString("00");
        }

        public Zone Clone()
        {
            return (Zone)MemberwiseClone();
        }

        static string Clean(string s)
        {
            return (s ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        public string Serialize()
        {
            return string.Join("\t", new string[] {
                Id, Clean(Name), Seconds.ToString(), X.ToString(), Y.ToString(), W.ToString(), H.ToString(),
                RefW.ToString(), RefH.ToString(), AnchorRight ? "1" : "0", AnchorBottom ? "1" : "0",
                OnClick ? "1" : "0", ((int)Key).ToString(), ((int)Mods).ToString(), Restart ? "1" : "0",
                CustomPos ? "1" : "0", OffX.ToString(), OffY.ToString(), Clean(Icon), Kind, BoxH.ToString(), KeepAtZero ? "1" : "0", HideBox ? "1" : "0",
                Clean(Sound), WarnSec.ToString(), Clean(WarnSound), KeyOnly ? "1" : "0",
                Multi ? "1" : "0", Clean(Actions), Disabled ? "1" : "0" });
        }

        public static Zone Parse(string line)
        {
            string[] f = line.Split('\t');
            if (f.Length < 19) return null;
            try
            {
                Zone z = new Zone();
                z.Id = f[0]; z.Name = f[1]; z.Seconds = int.Parse(f[2]);
                z.X = int.Parse(f[3]); z.Y = int.Parse(f[4]); z.W = int.Parse(f[5]); z.H = int.Parse(f[6]);
                z.RefW = int.Parse(f[7]); z.RefH = int.Parse(f[8]);
                z.AnchorRight = f[9] == "1"; z.AnchorBottom = f[10] == "1";
                z.OnClick = f[11] == "1"; z.Key = (Keys)int.Parse(f[12]); z.Mods = (Keys)int.Parse(f[13]) & Keys.Modifiers;
                z.Restart = f[14] == "1"; z.CustomPos = f[15] == "1";
                z.OffX = int.Parse(f[16]); z.OffY = int.Parse(f[17]); z.Icon = f[18];
                if (f.Length > 19 && f[19] == "spell") z.Kind = "spell";
                int bh;
                if (f.Length > 20 && int.TryParse(f[20], out bh)) z.BoxH = Math.Max(0, Math.Min(200, bh));
                if (f.Length > 21) z.KeepAtZero = f[21] == "1";
                if (f.Length > 22) z.HideBox = f[22] == "1";
                if (f.Length > 23) z.Sound = f[23];
                int ws;
                if (f.Length > 24 && int.TryParse(f[24], out ws)) z.WarnSec = Math.Max(0, ws);
                if (f.Length > 25) z.WarnSound = f[25];
                if (f.Length > 26) z.KeyOnly = f[26] == "1";
                if (f.Length > 27) z.Multi = f[27] == "1";
                if (f.Length > 28) z.Actions = f[28];
                if (f.Length > 29) z.Disabled = f[29] == "1";
                if (z.RefW < 10 || z.RefH < 10 || z.Seconds < 1) return null;
                return z;
            }
            catch { return null; }
        }
    }

    // ======================================================================
    // Settings (%APPDATA%\TibiaTimers\settings.ini)
    // ======================================================================
    class Settings
    {
        public string Folder;
        public bool Enabled = true;
        public bool Sound = true;
        public bool AlwaysShow = false;
        public bool ShowItems = true, ShowSpells = true, ShowOutlines = false;
        public bool OutlineNames = true;          // name under each slot frame
        public bool OutlineKept = false;          // red frame on the slot while its timer waits at 0:00
        public bool OutlineBlink = false;         // ... and it blinks
        public bool AutoLabels = true;
        public bool LabelRightClick = true;
        public bool PicRepair1 = false;
        public bool SeedsRead2 = false;           // read the newest screenshot once more after new built-in names           // one-time repair after another char's screenshot was read       // right click on a button picture -> small menu
        public string LastLabelShot = "";         // the screenshot the text buttons were last read from            // a new Tibia screenshot -> read the text buttons again
        public bool OutlineBurst = true;          // ... flashes big and fast when the timer runs out
        public int OutlineBurstEvery = 30;        // ... and again every N seconds while it waits (0 = only once)
        public bool OutlinesInObs = true;         // the frames in the OBS overlay too
        public int MinSeconds = 0;
        public bool AutoProfile = true;   // switch to the profile named like the logged-in character
        public int Volume = 80;
        public string Style = "box";
        public int BoxOpacity = 93;
        public bool ShowIcon = true, ShowName = false;
        public int BarColor = Color.FromArgb(232, 178, 54).ToArgb();
        public bool DrainRight = false; // bar empties towards the right (default: towards the left)
        public string IconShape = "square"; // square | round | small
        public bool WikiImages = true;
        public List<string> MuteKeys = new List<string>(); // timers (by name) that make no sound
        public Dictionary<string, int> CdOverride = new Dictionary<string, int>(); // your own cooldown times (by name)
        public bool KeepAll = false;                       // every timer stays at 0:00 until used again
        public List<string> KeepKeys = new List<string>(); // timers (by name) that stay at 0:00, set by right-click
        public bool HideAll = false;
        public Keys HideKey = Keys.None, HideMods = Keys.None;

        // profiles: each has its own slots + timer positions
        public List<string> ProfileNames = new List<string>();
        public Dictionary<string, List<Zone>> Profiles = new Dictionary<string, List<Zone>>();
        public string Active = "Default";
        public Dictionary<string, List<Extra>> ExtraProfiles = new Dictionary<string, List<Extra>>();

        public List<Extra> Extras { get { return ProfileExtras(Active); } }

        public Dictionary<string, List<Dock>> DockProfiles = new Dictionary<string, List<Dock>>();
        public Dictionary<string, string> CharProfile = new Dictionary<string, string>(); // character (lower case) -> profile it uses
        public Dictionary<string, List<string>> CharAliases = new Dictionary<string, List<string>>(); // character (lower case) -> its former names
        public static readonly string[][] KnownRenames = { new string[] { "toza", "Last Goordito" } };   // told by hand
        // OBS
        public bool ObsBadge = false;            // LIVE / REC badge on top of Tibia
        public int ObsPort = 4455;
        public string ObsPassword = "";
        public int BadgeX = 8, BadgeY = 8;       // relative to Tibia's game area
        public float BadgeScale = 1f;            // Alt + drag
        public bool BadgeTime = true;            // "REC  4:19" or just "REC"
        public bool BadgeLive = true, BadgeRec = true;   // which ones to show
        public bool BadgeNotRec = false;                // "NOT REC" while OBS isn't recording
        public bool BadgeNotRecFlash = true;            // ... and flash it as a reminder
        public int BadgeFlashEvery = 5;                 // minutes
        public bool BadgeDisk = true;                   // warn when the recording drive gets full
        public double LastRecRate = 0;                  // bytes / second of your last recording (to guess hours while not recording)
        public bool OverlayOn = false;           // Browser Source page for OBS
        public int OverlayPort = 47811;
        public string OverlayArea = "tibia";     // tibia = only Tibia's game area (Game / Window Capture) | screen = the whole monitor (Display Capture)
        public bool OverlayAreaPicked = false;   // picked by hand on the OBS page
        public int OverlayDX = 0, OverlayDY = 0;   // nudge, in pixels
        public int ObsOpacity = 0;                 // see-through level in OBS (0 = same as on screen)
        // booked spawns from Tibia Bestiary
        public bool BookingsOn = false;
        public string BookingsFile = "";          // (old) Tibia Bestiary file - only used to find your TibiaLoot board
        public string LootServer = "";            // TibiaLoot board: the number after /servers/ (empty = take it from Tibia Bestiary)
        public int BookX = 8, BookY = 120;        // relative to Tibia's game area
        public float BookScale = 1f;              // size of the cards (Alt + drag)
        public int BookOpacity = 0;               // see-through of the cards (0 = same as the timers)
        public int BookObsOpacity = 0;            // ... and in OBS (0 = same as on screen)
        public bool BookPrev = false, BookNext = false; // also show who has the spawn before / after you
        public bool BookPrevOffline = true;       // "before" only while they're offline
        public bool BookPrevTimed = true;         // ... and only shortly before your hunt
        public int BookPrevMin = 60;
        public bool BookPrevLastTimed = true;     // its "last online" only shortly before your hunt
        public int BookPrevLastMin = 30;
        public bool BookNextOnline = false;       // "after" only while they're online
        public bool BookNextTimed = true;         // ... and only shortly before your hunt ends
        public int BookNextMin = 30;
        public bool BookNextLastTimed = true;     // its "last online" only shortly before your hunt ends
        public int BookNextLastMin = 30;
        public List<string> BookAlso = new List<string>();   // always show these characters' bookings too, whoever is logged in
        public bool BookPrevGapOn = true, BookNextGapOn = true;  // only right before / after you ...
        public int BookPrevGapMin = 60, BookNextGapMin = 60;     // ... within this many minutes
        public bool BookFreeAfter = true;         // "Free after you until 08:15"
        // quick timers (Ctrl + Alt + R): raid messages, own timers, stopwatches
        public bool QuickOn = true;
        public Keys QuickKeys = Keys.Alt | Keys.T;                       // quick timers window
        public Keys SpawnKeys = Keys.Control | Keys.Alt | Keys.B;        // find a spawn's bookings
        public Keys SpawnToggleKeys = Keys.Alt | Keys.B;                 // hide / show the spawn cards (while Tibia is in front)
        public Keys OwnToggleKeys = Keys.Alt | Keys.O;                   // hide / show your own booking cards (while Tibia is in front)
        public Keys MarkKeys = Keys.Alt | Keys.Oemplus;
        public Keys PasteKeys = Keys.Control | Keys.Alt | Keys.V;   // paste the clipboard picture onto Tibia
        public Keys PicsToggleKeys = Keys.Alt | Keys.V;             // hide / show your own pictures (while Tibia is in front)
        public bool OwnPicsHidden = false;
        public Dictionary<string, bool> Folds = new Dictionary<string, bool>();
        public bool WikiProxy = true;
        public bool MaraFixed = false;   // refused picture downloads: try through wsrv.nl   // settings sections open / closed                  // draw an area marker on Tibia (while Tibia is in front)
        public bool BookHidden = false, SpawnHidden = false;
        public Dictionary<string, Rectangle> WinBounds = new Dictionary<string, Rectangle>();   // where our windows were, and how big             // hidden with those keys (stays through restarts)
        public int SpawnWinX = int.MinValue, SpawnWinY = int.MinValue;
        public int QuickX = 300, QuickY = 120;    // where the last one was put (new ones go there)
        public float QuickScale = 1f;
        public int QuickOpacity = 0;
        public int SpawnOpacity = 0;              // spawn cards (Ctrl + Alt + B), 0 = like the quick timers
        public bool QuickPics = true, QuickCity = true, QuickNext = true, QuickEnd = true, QuickMsg = false, QuickClock = false, QuickSavePics = true;
        public int QuickMaxPics = 3, QuickKeep = 60;
        public int QuickWinX = int.MinValue, QuickWinY = int.MinValue;   // where the Ctrl + Alt + R window was   // pictures per box; seconds a finished timer stays
        public string QuickSound = "builtin:Asterisk";
        // which corner of a card stays put ("tl", "tr", "bl", "br"); the card grows away from it. "" = old save (top-left)
        public string BookAnchor = "", MusicAnchor = "", QuickAnchor = "";
        public bool MusicOn = false;              // "now playing" card (Spotify)
        public bool MusicOnlySpotify = true;      // false: any player Windows knows about (browser, ...)
        public bool MusicHidePaused = true;       // hide the card while paused
        public bool MusicElapsed = true;          // time played  "1:23"
        public bool MusicLeft = true;             // time left    "-2:22"
        public bool MusicLength = false;          // song length  "/ 3:45"
        public bool MusicBar = true;              // progress bar
        public string MusicCover = "cover";       // cover / icon / none
        public int MusicX = 8, MusicY = 40;
        public float MusicScale = 1f;
        public int MusicOpacity = 0, MusicObsOpacity = 0;
        public bool BookPic = false;              // creature pictures on the left of the card
        public bool BookExp = false;              // your exp in that spawn (TibiaLoot stats)
        public string BookExpDays = "30d";        // 7d / 30d / 90d / 365d / all
        public bool BookCountdown = false;        // h:mm:ss countdown instead of "1:34 h left"
        public bool BookFlash = true;             // blink the card at start / warning / end
        public string BookStartSound = "none", BookEndSound = "none", BookWarnSound = "none";
        public int BookWarnMin = 0;
        public bool BookPeerFlash = false;        // blink when the person before / after you logs in or out
        public string BookPeerSound = "none";     // ... and / or a sound               // warning this many minutes before the end (0 = off)
        public bool CopiesFixed = false; // v1.14.0 copied the setup onto every new character - asked once which keep it

        // this character's name and the names it had before
        public List<string> NamesOf(string ch)
        {
            List<string> l = new List<string>();
            if (string.IsNullOrEmpty(ch)) return l;
            l.Add(ch);
            List<string> al;
            if (CharAliases.TryGetValue(ch.ToLowerInvariant(), out al))
                foreach (string a in al) if (!l.Exists(x => string.Equals(x, a, StringComparison.OrdinalIgnoreCase))) l.Add(a);
            return l;
        }

        // the profile this character uses: its link, else a profile with the same name
        public string ProfileForChar(string ch)
        {
            if (string.IsNullOrEmpty(ch)) return null;
            string p;
            if (CharProfile.TryGetValue(ch.ToLowerInvariant(), out p) && ProfileNames.Contains(p)) return p;
            foreach (string n in ProfileNames) if (string.Equals(n, CleanName(ch), StringComparison.OrdinalIgnoreCase)) return n;
            return null;
        }

        public List<string> CharsOf(string profile)
        {
            List<string> l = new List<string>();
            foreach (KeyValuePair<string, string> kv in CharProfile) if (kv.Value == profile) l.Add(kv.Key);
            return l;
        }
        public List<Dock> Docks { get { return ProfileDocks(Active); } }

        public List<Dock> ProfileDocks(string name)
        {
            List<Dock> list;
            if (!DockProfiles.TryGetValue(name, out list)) { list = new List<Dock>(); DockProfiles[name] = list; }
            return list;
        }

        public List<Extra> ProfileExtras(string name)
        {
            List<Extra> list;
            if (!ExtraProfiles.TryGetValue(name, out list)) { list = new List<Extra>(); ExtraProfiles[name] = list; }
            return list;
        }

        public List<Zone> Zones
        {
            get { return ProfileZones(Active); }
            set { Profiles[Active] = value; }
        }

        public List<Zone> ProfileZones(string name)
        {
            List<Zone> list;
            if (!Profiles.TryGetValue(name, out list))
            {
                list = new List<Zone>();
                Profiles[name] = list;
                if (!ProfileNames.Contains(name)) ProfileNames.Add(name);
            }
            return list;
        }

        // the OBS password is stored encrypted for this Windows user (DPAPI), not as plain text
        static string Hide(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            try
            {
                byte[] b = System.Security.Cryptography.ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
                return "dp:" + Convert.ToBase64String(b);
            }
            catch { return ""; }
        }

        static string Unhide(string stored)
        {
            if (string.IsNullOrEmpty(stored) || !stored.StartsWith("dp:")) return "";
            try
            {
                byte[] b = System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(stored.Substring(3)), null, System.Security.Cryptography.DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(b);
            }
            catch { return ""; }
        }

        public static string CleanName(string n)
        {
            return (n ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Replace("=", " ").Trim();
        }

        public static string Dir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TibiaTimers"); }
        }
        static string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public static string DefaultFolder
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    @"Tibia\packages\Tibia\screenshots");
            }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            s.Folder = DefaultFolder;
            try
            {
                if (File.Exists(FilePath))
                {
                    foreach (string line in File.ReadAllLines(FilePath))
                    {
                        int i = line.IndexOf('=');
                        if (i <= 0) continue;
                        string key = line.Substring(0, i).Trim();
                        string val = line.Substring(i + 1);
                        if (key == "Folder" && val.Trim().Length > 0) s.Folder = val.Trim();
                        else if (key == "Enabled") s.Enabled = val.Trim() == "1";
                        else if (key == "Sound") s.Sound = val.Trim() == "1";
                        else if (key == "AlwaysShow") s.AlwaysShow = val.Trim() == "1";
                        else if (key == "ShowItems") s.ShowItems = val.Trim() == "1";
                        else if (key == "ShowSpells") s.ShowSpells = val.Trim() == "1";
                        else if (key == "ShowOutlines") s.ShowOutlines = val.Trim() == "1";
                        else if (key == "OutlineNames") s.OutlineNames = val.Trim() == "1";
                        else if (key == "OutlineKept") s.OutlineKept = val.Trim() == "1";
                        else if (key == "OutlineBlink") s.OutlineBlink = val.Trim() == "1";
                        else if (key == "OutlineBurst") s.OutlineBurst = val.Trim() == "1";
                        else if (key == "AutoLabels") s.AutoLabels = val.Trim() == "1";
                        else if (key == "LabelRightClick") s.LabelRightClick = val.Trim() == "1";
                        else if (key == "PicRepair1") s.PicRepair1 = val.Trim() == "1";
                        else if (key == "SeedsRead2") s.SeedsRead2 = val.Trim() == "1";
                        else if (key == "LastLabelShot") s.LastLabelShot = val.Trim();
                        else if (key == "OutlineBurstEvery") { int n; if (int.TryParse(val.Trim(), out n) && n >= 0 && n <= 600) s.OutlineBurstEvery = n; }
                        else if (key == "OutlinesInObs") s.OutlinesInObs = val.Trim() == "1";
                        else if (key == "MinSeconds") { int n; if (int.TryParse(val.Trim(), out n)) s.MinSeconds = Math.Max(0, n); }
                        else if (key == "Zone") { Zone z = Zone.Parse(val); if (z != null) s.ProfileZones("Default").Add(z); }
                        else if (key == "Profile" && CleanName(val).Length > 0) s.ProfileZones(CleanName(val));
                        else if (key == "PZone")
                        {
                            int t = val.IndexOf('\t');
                            if (t > 0) { Zone z = Zone.Parse(val.Substring(t + 1)); if (z != null) s.ProfileZones(val.Substring(0, t)).Add(z); }
                        }
                        else if (key == "Active" && CleanName(val).Length > 0) s.Active = CleanName(val);
                        else if (key == "PDock")
                        {
                            string[] f = val.Split('\t');
                            int x, y, h;
                            if (f.Length >= 6 && int.TryParse(f[2], out x) && int.TryParse(f[3], out y) && int.TryParse(f[4], out h))
                            {
                                Dock d = new Dock();
                                d.Id = f[1]; d.X = x; d.Y = y; d.H = h;
                                d.Members.AddRange(f[5].Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                                s.ProfileDocks(f[0]).Add(d);
                            }
                        }
                        else if (key == "PExtra")
                        {
                            string[] f = val.Split('\t');
                            int x, y, h;
                            if (f.Length >= 5 && int.TryParse(f[2], out x) && int.TryParse(f[3], out y) && int.TryParse(f[4], out h))
                            {
                                Extra ex = new Extra();
                                ex.Name = f[1]; ex.X = x; ex.Y = y; ex.H = h;
                                if (f.Length > 5 && f[5].Length > 0) ex.Id = f[5];
                                if (f.Length > 6) ex.Track = f[6] == "1";
                                if (f.Length > 7) ex.Always = f[7] == "1";
                                if (f.Length > 8) ex.Off = f[8] == "1";
                                s.ProfileExtras(f[0]).Add(ex);
                            }
                        }
                        else if (key == "AutoProfile") s.AutoProfile = val.Trim() == "1";
                        else if (key == "CopiesFixed") s.CopiesFixed = val.Trim() == "1";
                        else if (key == "CharAlias")
                        {
                            int t = val.IndexOf('\t');
                            if (t > 0)
                            {
                                List<string> al = new List<string>();
                                foreach (string a in val.Substring(t + 1).Split('|')) if (a.Trim().Length > 0) al.Add(a.Trim());
                                s.CharAliases[val.Substring(0, t).Trim().ToLowerInvariant()] = al;
                            }
                        }
                        else if (key == "CharProfile")
                        {
                            int t = val.IndexOf('\t');
                            if (t > 0) s.CharProfile[val.Substring(0, t).Trim().ToLowerInvariant()] = val.Substring(t + 1).Trim();
                        }
                        else if (key == "BookingsOn") s.BookingsOn = val.Trim() == "1";
                        else if (key == "BookPrev") s.BookPrev = val.Trim() == "1";
                        else if (key == "BookPic") s.BookPic = val.Trim() == "1";
                        else if (key == "MusicOn") s.MusicOn = val.Trim() == "1";
                        else if (key == "BookAnchor") s.BookAnchor = val.Trim();
                        else if (key == "MusicAnchor") s.MusicAnchor = val.Trim();
                        else if (key == "QuickAnchor") s.QuickAnchor = val.Trim();
                        else if (key == "QuickOn") s.QuickOn = val.Trim() == "1";
                        else if (key == "QuickKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickKeys = (Keys)n == (Keys.Control | Keys.Alt | Keys.T) ? Keys.Alt | Keys.T : (Keys)n; }   // old default -> Alt + T
                        else if (key == "SpawnKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.SpawnKeys = (Keys)n; }
                        else if (key == "OwnToggleKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.OwnToggleKeys = (Keys)n; }
                        else if (key == "MarkKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.MarkKeys = (Keys)n; }
                        else if (key == "PasteKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.PasteKeys = (Keys)n; }
                        else if (key == "PicsToggleKeys") { int n; if (int.TryParse(val.Trim(), out n)) s.PicsToggleKeys = (Keys)n; }
                        else if (key == "OwnPicsHidden") s.OwnPicsHidden = val.Trim() == "1";
                        else if (key == "WikiProxy") s.WikiProxy = val.Trim() == "1";
                        else if (key == "MaraFixed") s.MaraFixed = val.Trim() == "1";
                        else if (key == "Fold") { string[] fp = val.Split('\t'); if (fp.Length == 2) s.Folds[fp[0]] = fp[1] == "1"; }
                        else if (key == "BookHidden") s.BookHidden = val.Trim() == "1";
                        else if (key == "WinBounds")
                        {
                            string[] wb = val.Split('\t');
                            int bx, by, bw, bh;
                            if (wb.Length == 5 && int.TryParse(wb[1], out bx) && int.TryParse(wb[2], out by) && int.TryParse(wb[3], out bw) && int.TryParse(wb[4], out bh))
                                s.WinBounds[wb[0]] = new Rectangle(bx, by, bw, bh);
                        }
                        else if (key == "SpawnHidden") s.SpawnHidden = val.Trim() == "1";
                        else if (key == "SpawnToggleKeys2") { int n; if (int.TryParse(val.Trim(), out n)) s.SpawnToggleKeys = (Keys)n; }   // "2": Alt + B from 1.23.1 on
                        else if (key == "SpawnWinX") { int n; if (int.TryParse(val.Trim(), out n)) s.SpawnWinX = n; }
                        else if (key == "SpawnWinY") { int n; if (int.TryParse(val.Trim(), out n)) s.SpawnWinY = n; }
                        else if (key == "QuickX") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickX = n; }
                        else if (key == "QuickY") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickY = n; }
                        else if (key == "QuickScale") { float f; if (float.TryParse(val.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) s.QuickScale = Math.Max(0.6f, Math.Min(2.5f, f)); }
                        else if (key == "SpawnOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.SpawnOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "QuickOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "QuickPics") s.QuickPics = val.Trim() == "1";
                        else if (key == "QuickCity") s.QuickCity = val.Trim() == "1";
                        else if (key == "QuickNext") s.QuickNext = val.Trim() == "1";
                        else if (key == "QuickEnd") s.QuickEnd = val.Trim() == "1";
                        else if (key == "QuickMsg") s.QuickMsg = val.Trim() == "1";
                        else if (key == "QuickClock") s.QuickClock = val.Trim() == "1";
                        else if (key == "QuickSavePics") s.QuickSavePics = val.Trim() == "1";
                        else if (key == "QuickMaxPics") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickMaxPics = Math.Max(1, Math.Min(10, n)); }
                        else if (key == "QuickKeep") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickKeep = Math.Max(0, Math.Min(3600, n)); }
                        else if (key == "QuickSound") s.QuickSound = val.Trim();
                        else if (key == "QuickWinX") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickWinX = n; }
                        else if (key == "QuickWinY") { int n; if (int.TryParse(val.Trim(), out n)) s.QuickWinY = n; }
                        else if (key == "BookPrevGapOn") s.BookPrevGapOn = val.Trim() == "1";
                        else if (key == "BookAlso") { s.BookAlso = new List<string>(); foreach (string a in val.Split('|')) if (a.Trim().Length > 0) s.BookAlso.Add(a.Trim()); }
                        else if (key == "BookNextGapOn") s.BookNextGapOn = val.Trim() == "1";
                        else if (key == "BookFreeAfter") s.BookFreeAfter = val.Trim() == "1";
                        else if (key == "BookPrevGapMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookPrevGapMin = Math.Min(1440, n); }
                        else if (key == "BookNextGapMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookNextGapMin = Math.Min(1440, n); }
                        else if (key == "MusicOnlySpotify") s.MusicOnlySpotify = val.Trim() == "1";
                        else if (key == "MusicHidePaused2") s.MusicHidePaused = val.Trim() == "1";   // "2": hidden by default from 1.19.8 on
                        else if (key == "MusicElapsed") s.MusicElapsed = val.Trim() == "1";
                        else if (key == "MusicLeft") s.MusicLeft = val.Trim() == "1";
                        else if (key == "MusicLength") s.MusicLength = val.Trim() == "1";
                        else if (key == "MusicBar") s.MusicBar = val.Trim() == "1";
                        else if (key == "MusicCover") { string c = val.Trim(); if (c == "cover" || c == "icon" || c == "none") s.MusicCover = c; }
                        else if (key == "MusicX") { int n; if (int.TryParse(val.Trim(), out n)) s.MusicX = n; }
                        else if (key == "MusicY") { int n; if (int.TryParse(val.Trim(), out n)) s.MusicY = n; }
                        else if (key == "MusicScale") { float f; if (float.TryParse(val.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) s.MusicScale = Math.Max(0.6f, Math.Min(2.5f, f)); }
                        else if (key == "MusicOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.MusicOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "MusicObsOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.MusicObsOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "BookPrevOffline") s.BookPrevOffline = val.Trim() == "1";
                        else if (key == "BookNextOnline") s.BookNextOnline = val.Trim() == "1";
                        else if (key == "BookPrevTimed") s.BookPrevTimed = val.Trim() == "1";
                        else if (key == "BookNextTimed") s.BookNextTimed = val.Trim() == "1";
                        else if (key == "BookPrevLastTimed") s.BookPrevLastTimed = val.Trim() == "1";
                        else if (key == "BookNextLastTimed") s.BookNextLastTimed = val.Trim() == "1";
                        else if (key == "BookPrevMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookPrevMin = Math.Min(1440, n); }
                        else if (key == "BookNextMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookNextMin = Math.Min(1440, n); }
                        else if (key == "BookPrevLastMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookPrevLastMin = Math.Min(1440, n); }
                        else if (key == "BookNextLastMin") { int n; if (int.TryParse(val.Trim(), out n) && n > 0) s.BookNextLastMin = Math.Min(1440, n); }
                        else if (key == "BookExp") s.BookExp = val.Trim() == "1";
                        else if (key == "BookExpDays") { string d = val.Trim(); if (d == "7d" || d == "30d" || d == "90d" || d == "365d" || d == "all") s.BookExpDays = d; }
                        else if (key == "BookScale") { float f; if (float.TryParse(val.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) s.BookScale = Math.Max(0.6f, Math.Min(2.5f, f)); }
                        else if (key == "BookObsOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.BookObsOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "BookOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.BookOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "BookNext") s.BookNext = val.Trim() == "1";
                        else if (key == "BookCountdown") s.BookCountdown = val.Trim() == "1";
                        else if (key == "BookFlash") s.BookFlash = val.Trim() == "1";
                        else if (key == "BookStartSound") s.BookStartSound = val.Trim();
                        else if (key == "BookEndSound") s.BookEndSound = val.Trim();
                        else if (key == "BookWarnSound") s.BookWarnSound = val.Trim();
                        else if (key == "BookPeerFlash") s.BookPeerFlash = val.Trim() == "1";
                        else if (key == "BookPeerSound") s.BookPeerSound = val.Trim();
                        else if (key == "BookWarnMin") { int n; if (int.TryParse(val.Trim(), out n)) s.BookWarnMin = Math.Max(0, Math.Min(120, n)); }
                        else if (key == "BookingsFile") s.BookingsFile = val.Trim();
                        else if (key == "LootServer") s.LootServer = val.Trim();
                        else if (key == "BookX") { int n; if (int.TryParse(val.Trim(), out n)) s.BookX = n; }
                        else if (key == "BookY") { int n; if (int.TryParse(val.Trim(), out n)) s.BookY = n; }
                        else if (key == "ObsBadge") s.ObsBadge = val.Trim() == "1";
                        else if (key == "ObsPort") { int n; if (int.TryParse(val.Trim(), out n) && n > 0 && n < 65536) s.ObsPort = n; }
                        else if (key == "ObsPassword") s.ObsPassword = Unhide(val.Trim());
                        else if (key == "BadgeX") { int n; if (int.TryParse(val.Trim(), out n)) s.BadgeX = n; }
                        else if (key == "BadgeScale") { float f; if (float.TryParse(val.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) s.BadgeScale = Math.Max(0.6f, Math.Min(3f, f)); }
                        else if (key == "BadgeTime") s.BadgeTime = val.Trim() == "1";
                        else if (key == "BadgeLive") s.BadgeLive = val.Trim() == "1";
                        else if (key == "BadgeRec") s.BadgeRec = val.Trim() == "1";
                        else if (key == "BadgeNotRec") s.BadgeNotRec = val.Trim() == "1";
                        else if (key == "BadgeDisk") s.BadgeDisk = val.Trim() == "1";
                        else if (key == "LastRecRate") { double r; if (double.TryParse(val.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out r)) s.LastRecRate = r; }
                        else if (key == "BadgeNotRecFlash") s.BadgeNotRecFlash = val.Trim() == "1";
                        else if (key == "BadgeFlashEvery") { int n; if (int.TryParse(val.Trim(), out n) && n >= 1 && n <= 120) s.BadgeFlashEvery = n; }
                        else if (key == "BadgeY") { int n; if (int.TryParse(val.Trim(), out n)) s.BadgeY = n; }
                        else if (key == "OverlayOn") s.OverlayOn = val.Trim() == "1";
                        else if (key == "ObsOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.ObsOpacity = n <= 0 ? 0 : Math.Max(10, Math.Min(100, n)); }
                        else if (key == "OverlayDX") { int n; if (int.TryParse(val.Trim(), out n)) s.OverlayDX = n; }
                        else if (key == "OverlayDY") { int n; if (int.TryParse(val.Trim(), out n)) s.OverlayDY = n; }
                        else if (key == "OverlayArea") s.OverlayArea = val.Trim() == "screen" ? "screen" : "tibia";
                        else if (key == "OverlayAreaPicked") s.OverlayAreaPicked = val.Trim() == "1";
                        else if (key == "OverlayPort") { int n; if (int.TryParse(val.Trim(), out n) && n > 1024 && n < 65536) s.OverlayPort = n; }
                        else if (key == "Volume") { int n; if (int.TryParse(val.Trim(), out n)) s.Volume = Math.Max(0, Math.Min(100, n)); }
                        else if (key == "Style") { string v = val.Trim(); s.Style = v == "bar" || v == "boxbar" ? v : "box"; }
                        else if (key == "BoxOpacity") { int n; if (int.TryParse(val.Trim(), out n)) s.BoxOpacity = Math.Max(10, Math.Min(100, n)); }
                        else if (key == "ShowIcon") s.ShowIcon = val.Trim() == "1";
                        else if (key == "ShowName") s.ShowName = val.Trim() == "1";
                        else if (key == "BarColor") { int n; if (int.TryParse(val.Trim(), out n)) s.BarColor = n; }
                        else if (key == "WikiImages") s.WikiImages = val.Trim() == "1";
                        else if (key == "DrainRight") s.DrainRight = val.Trim() == "1";
                        else if (key == "IconShape") { string v = val.Trim(); s.IconShape = v == "round" || v == "small" ? v : "square"; }
                        else if (key == "KeepAll") s.KeepAll = val.Trim() == "1";
                        else if (key == "CdOverride")
                        {
                            foreach (string part in val.Split('|'))
                            {
                                string[] kv = part.Split('~');
                                int sec;
                                if (kv.Length == 2 && kv[0].Trim().Length > 0 && int.TryParse(kv[1], out sec) && sec > 0) s.CdOverride[kv[0].Trim()] = sec;
                            }
                        }
                        else if (key == "MuteKeys") { foreach (string k in val.Split('|')) if (k.Trim().Length > 0) s.MuteKeys.Add(k.Trim()); }
                        else if (key == "KeepKeys") { foreach (string k in val.Split('|')) if (k.Trim().Length > 0) s.KeepKeys.Add(k.Trim()); }
                        else if (key == "HideAll") s.HideAll = val.Trim() == "1";
                        else if (key == "HideKey") { int n; if (int.TryParse(val.Trim(), out n)) s.HideKey = (Keys)n; }
                        else if (key == "HideMods") { int n; if (int.TryParse(val.Trim(), out n)) s.HideMods = (Keys)n & Keys.Modifiers; }
                    }
                }
            }
            catch { }
            s.ProfileZones(s.Active); // make sure the active one exists
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                List<string> lines = new List<string>();
                lines.Add("Folder=" + Folder);
                lines.Add("Enabled=" + (Enabled ? "1" : "0"));
                lines.Add("Sound=" + (Sound ? "1" : "0"));
                lines.Add("AlwaysShow=" + (AlwaysShow ? "1" : "0"));
                lines.Add("ShowItems=" + (ShowItems ? "1" : "0"));
                lines.Add("ShowSpells=" + (ShowSpells ? "1" : "0"));
                lines.Add("ShowOutlines=" + (ShowOutlines ? "1" : "0"));
                lines.Add("OutlineNames=" + (OutlineNames ? "1" : "0"));
                lines.Add("OutlineKept=" + (OutlineKept ? "1" : "0"));
                lines.Add("OutlineBlink=" + (OutlineBlink ? "1" : "0"));
                lines.Add("OutlineBurst=" + (OutlineBurst ? "1" : "0"));
                lines.Add("AutoLabels=" + (AutoLabels ? "1" : "0"));
                lines.Add("LabelRightClick=" + (LabelRightClick ? "1" : "0"));
                lines.Add("PicRepair1=" + (PicRepair1 ? "1" : "0"));
                lines.Add("SeedsRead2=" + (SeedsRead2 ? "1" : "0"));
                lines.Add("LastLabelShot=" + LastLabelShot);
                lines.Add("OutlineBurstEvery=" + OutlineBurstEvery);
                lines.Add("OutlinesInObs=" + (OutlinesInObs ? "1" : "0"));
                lines.Add("MinSeconds=" + MinSeconds);
                lines.Add("AutoProfile=" + (AutoProfile ? "1" : "0"));
                lines.Add("CopiesFixed=" + (CopiesFixed ? "1" : "0"));
                foreach (KeyValuePair<string, string> kv in CharProfile) lines.Add("CharProfile=" + CleanName(kv.Key) + "\t" + CleanName(kv.Value));
                foreach (KeyValuePair<string, List<string>> kv in CharAliases) lines.Add("CharAlias=" + CleanName(kv.Key) + "\t" + string.Join("|", kv.Value.ConvertAll(CleanName).ToArray()));
                lines.Add("Volume=" + Volume);
                lines.Add("BookingsOn=" + (BookingsOn ? "1" : "0"));
                lines.Add("BookPrev=" + (BookPrev ? "1" : "0"));
                lines.Add("BookPic=" + (BookPic ? "1" : "0"));
                lines.Add("MusicOn=" + (MusicOn ? "1" : "0"));
                lines.Add("BookAnchor=" + BookAnchor);
                lines.Add("MusicAnchor=" + MusicAnchor);
                lines.Add("QuickAnchor=" + QuickAnchor);
                lines.Add("QuickOn=" + (QuickOn ? "1" : "0"));
                lines.Add("QuickKeys=" + (int)QuickKeys);
                lines.Add("SpawnKeys=" + (int)SpawnKeys);
                lines.Add("SpawnToggleKeys2=" + (int)SpawnToggleKeys);
                lines.Add("OwnToggleKeys=" + (int)OwnToggleKeys);
                lines.Add("MarkKeys=" + (int)MarkKeys);
                lines.Add("PasteKeys=" + (int)PasteKeys);
                lines.Add("PicsToggleKeys=" + (int)PicsToggleKeys);
                lines.Add("OwnPicsHidden=" + (OwnPicsHidden ? "1" : "0"));
                lines.Add("WikiProxy=" + (WikiProxy ? "1" : "0"));
                lines.Add("MaraFixed=" + (MaraFixed ? "1" : "0"));
                foreach (KeyValuePair<string, bool> kv in Folds) lines.Add("Fold=" + kv.Key + "\t" + (kv.Value ? "1" : "0"));
                lines.Add("BookHidden=" + (BookHidden ? "1" : "0"));
                foreach (KeyValuePair<string, Rectangle> kv in WinBounds)
                    lines.Add("WinBounds=" + kv.Key + "\t" + kv.Value.X + "\t" + kv.Value.Y + "\t" + kv.Value.Width + "\t" + kv.Value.Height);
                lines.Add("SpawnHidden=" + (SpawnHidden ? "1" : "0"));
                if (SpawnWinX != int.MinValue) { lines.Add("SpawnWinX=" + SpawnWinX); lines.Add("SpawnWinY=" + SpawnWinY); }
                lines.Add("QuickX=" + QuickX);
                lines.Add("QuickY=" + QuickY);
                lines.Add("QuickScale=" + QuickScale.ToString(System.Globalization.CultureInfo.InvariantCulture));
                lines.Add("QuickOpacity=" + QuickOpacity);
                lines.Add("SpawnOpacity=" + SpawnOpacity);
                lines.Add("QuickPics=" + (QuickPics ? "1" : "0"));
                lines.Add("QuickCity=" + (QuickCity ? "1" : "0"));
                lines.Add("QuickNext=" + (QuickNext ? "1" : "0"));
                lines.Add("QuickEnd=" + (QuickEnd ? "1" : "0"));
                lines.Add("QuickMsg=" + (QuickMsg ? "1" : "0"));
                lines.Add("QuickClock=" + (QuickClock ? "1" : "0"));
                lines.Add("QuickSavePics=" + (QuickSavePics ? "1" : "0"));
                lines.Add("QuickMaxPics=" + QuickMaxPics);
                lines.Add("QuickKeep=" + QuickKeep);
                lines.Add("QuickSound=" + QuickSound);
                if (QuickWinX != int.MinValue) { lines.Add("QuickWinX=" + QuickWinX); lines.Add("QuickWinY=" + QuickWinY); }
                lines.Add("BookPrevGapOn=" + (BookPrevGapOn ? "1" : "0"));
                lines.Add("BookAlso=" + string.Join("|", BookAlso.ConvertAll(CleanName).ToArray()));
                lines.Add("BookNextGapOn=" + (BookNextGapOn ? "1" : "0"));
                lines.Add("BookFreeAfter=" + (BookFreeAfter ? "1" : "0"));
                lines.Add("BookPrevGapMin=" + BookPrevGapMin);
                lines.Add("BookNextGapMin=" + BookNextGapMin);
                lines.Add("MusicOnlySpotify=" + (MusicOnlySpotify ? "1" : "0"));
                lines.Add("MusicHidePaused2=" + (MusicHidePaused ? "1" : "0"));
                lines.Add("MusicElapsed=" + (MusicElapsed ? "1" : "0"));
                lines.Add("MusicLeft=" + (MusicLeft ? "1" : "0"));
                lines.Add("MusicLength=" + (MusicLength ? "1" : "0"));
                lines.Add("MusicBar=" + (MusicBar ? "1" : "0"));
                lines.Add("MusicCover=" + MusicCover);
                lines.Add("MusicX=" + MusicX);
                lines.Add("MusicY=" + MusicY);
                lines.Add("MusicScale=" + MusicScale.ToString(System.Globalization.CultureInfo.InvariantCulture));
                lines.Add("MusicOpacity=" + MusicOpacity);
                lines.Add("MusicObsOpacity=" + MusicObsOpacity);
                lines.Add("BookPrevOffline=" + (BookPrevOffline ? "1" : "0"));
                lines.Add("BookNextOnline=" + (BookNextOnline ? "1" : "0"));
                lines.Add("BookPrevTimed=" + (BookPrevTimed ? "1" : "0"));
                lines.Add("BookNextTimed=" + (BookNextTimed ? "1" : "0"));
                lines.Add("BookPrevLastTimed=" + (BookPrevLastTimed ? "1" : "0"));
                lines.Add("BookNextLastTimed=" + (BookNextLastTimed ? "1" : "0"));
                lines.Add("BookPrevMin=" + BookPrevMin);
                lines.Add("BookNextMin=" + BookNextMin);
                lines.Add("BookPrevLastMin=" + BookPrevLastMin);
                lines.Add("BookNextLastMin=" + BookNextLastMin);
                lines.Add("BookExp=" + (BookExp ? "1" : "0"));
                lines.Add("BookExpDays=" + BookExpDays);
                lines.Add("BookScale=" + BookScale.ToString(System.Globalization.CultureInfo.InvariantCulture));
                lines.Add("BookOpacity=" + BookOpacity);
                lines.Add("BookObsOpacity=" + BookObsOpacity);
                lines.Add("BookNext=" + (BookNext ? "1" : "0"));
                lines.Add("BookCountdown=" + (BookCountdown ? "1" : "0"));
                lines.Add("BookFlash=" + (BookFlash ? "1" : "0"));
                lines.Add("BookStartSound=" + CleanName(BookStartSound));
                lines.Add("BookEndSound=" + CleanName(BookEndSound));
                lines.Add("BookWarnSound=" + CleanName(BookWarnSound));
                lines.Add("BookWarnMin=" + BookWarnMin);
                lines.Add("BookPeerFlash=" + (BookPeerFlash ? "1" : "0"));
                lines.Add("BookPeerSound=" + CleanName(BookPeerSound));
                lines.Add("BookingsFile=" + CleanName(BookingsFile));
                lines.Add("LootServer=" + CleanName(LootServer));
                lines.Add("BookX=" + BookX);
                lines.Add("BookY=" + BookY);
                lines.Add("ObsBadge=" + (ObsBadge ? "1" : "0"));
                lines.Add("ObsPort=" + ObsPort);
                lines.Add("ObsPassword=" + Hide(ObsPassword));
                lines.Add("BadgeX=" + BadgeX);
                lines.Add("BadgeScale=" + BadgeScale.ToString(System.Globalization.CultureInfo.InvariantCulture));
                lines.Add("BadgeTime=" + (BadgeTime ? "1" : "0"));
                lines.Add("BadgeLive=" + (BadgeLive ? "1" : "0"));
                lines.Add("BadgeRec=" + (BadgeRec ? "1" : "0"));
                lines.Add("BadgeNotRec=" + (BadgeNotRec ? "1" : "0"));
                lines.Add("BadgeDisk=" + (BadgeDisk ? "1" : "0"));
                lines.Add("LastRecRate=" + LastRecRate.ToString(System.Globalization.CultureInfo.InvariantCulture));
                lines.Add("BadgeNotRecFlash=" + (BadgeNotRecFlash ? "1" : "0"));
                lines.Add("BadgeFlashEvery=" + BadgeFlashEvery);
                lines.Add("BadgeY=" + BadgeY);
                lines.Add("OverlayOn=" + (OverlayOn ? "1" : "0"));
                lines.Add("OverlayArea=" + (OverlayAreaPicked ? OverlayArea : "tibia"));
                lines.Add("OverlayAreaPicked=" + (OverlayAreaPicked ? "1" : "0"));
                lines.Add("ObsOpacity=" + ObsOpacity);
                lines.Add("OverlayDX=" + OverlayDX);
                lines.Add("OverlayDY=" + OverlayDY);
                lines.Add("OverlayPort=" + OverlayPort);
                lines.Add("Style=" + Style);
                lines.Add("BoxOpacity=" + BoxOpacity);
                lines.Add("ShowIcon=" + (ShowIcon ? "1" : "0"));
                lines.Add("ShowName=" + (ShowName ? "1" : "0"));
                lines.Add("BarColor=" + BarColor);
                lines.Add("DrainRight=" + (DrainRight ? "1" : "0"));
                lines.Add("IconShape=" + IconShape);
                lines.Add("WikiImages=" + (WikiImages ? "1" : "0"));
                lines.Add("KeepAll=" + (KeepAll ? "1" : "0"));
                lines.Add("MuteKeys=" + string.Join("|", MuteKeys.ToArray()));
                List<string> ov = new List<string>();
                foreach (KeyValuePair<string, int> kv in CdOverride) ov.Add(kv.Key.Replace("|", " ").Replace("~", " ") + "~" + kv.Value);
                lines.Add("CdOverride=" + string.Join("|", ov.ToArray()));
                lines.Add("KeepKeys=" + string.Join("|", KeepKeys.ToArray()));
                lines.Add("HideAll=" + (HideAll ? "1" : "0"));
                lines.Add("HideKey=" + (int)HideKey);
                lines.Add("HideMods=" + (int)HideMods);
                lines.Add("Active=" + Active);
                foreach (string pn in ProfileNames)
                {
                    lines.Add("Profile=" + pn);
                    foreach (Zone z in ProfileZones(pn)) lines.Add("PZone=" + pn + "\t" + z.Serialize());
                    foreach (Extra ex in ProfileExtras(pn))
                        lines.Add("PExtra=" + pn + "\t" + CleanName(ex.Name) + "\t" + ex.X + "\t" + ex.Y + "\t" + ex.H + "\t" + ex.Id + "\t" + (ex.Track ? "1" : "0") + "\t" + (ex.Always ? "1" : "0") + "\t" + (ex.Off ? "1" : "0"));
                    foreach (Dock d in ProfileDocks(pn))
                        if (d.Members.Count > 1)
                            lines.Add("PDock=" + pn + "\t" + d.Id + "\t" + d.X + "\t" + d.Y + "\t" + d.H + "\t" + string.Join(",", d.Members.ToArray()));
                }
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch { }
        }
    }

    // ======================================================================
    // Known items: built-in durations + every icon you've labelled (learned)
    // ======================================================================
    class LearnedIcon
    {
        public string Name;
        public int Seconds;
        public string File;
        public string Kind = "item";
        Pix pix;

        public Pix Pix
        {
            get
            {
                if (pix == null)
                {
                    Bitmap b = IconStore.LoadImage(File);
                    if (b != null) { pix = Pix.From(b); b.Dispose(); }
                }
                return pix;
            }
        }
    }

    static class IconStore
    {
        // Durations are editable in the timer window - change them if Tibia changes them.
        public static readonly string[][] Presets =
        {
            new string[] { "Berserk Potion", "600" },
            new string[] { "Mastermind Potion", "600" },
            new string[] { "Bullseye Potion", "600" },
        };

        public static List<LearnedIcon> All = new List<LearnedIcon>();

        public static string Folder { get { return Path.Combine(Settings.Dir, "icons"); } }
        static string IndexPath { get { return Path.Combine(Folder, "index.txt"); } }

        public static void Load()
        {
            All.Clear();
            try
            {
                if (!System.IO.File.Exists(IndexPath)) return;
                foreach (string line in System.IO.File.ReadAllLines(IndexPath))
                {
                    string[] f = line.Split('\t');
                    int sec;
                    if (f.Length < 3 || !int.TryParse(f[1], out sec)) continue;
                    LearnedIcon li = new LearnedIcon();
                    li.Name = f[0]; li.Seconds = sec; li.File = f[2];
                    if (f.Length > 3 && f[3] == "spell") li.Kind = "spell";
                    All.Add(li);
                }
            }
            catch { }
        }

        static void SaveIndex()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                List<string> lines = new List<string>();
                foreach (LearnedIcon li in All) lines.Add(li.Name + "\t" + li.Seconds + "\t" + li.File + "\t" + li.Kind);
                System.IO.File.WriteAllLines(IndexPath, lines.ToArray());
            }
            catch { }
        }

        public static LearnedIcon Find(string name)
        {
            foreach (LearnedIcon li in All)
                if (string.Equals(li.Name, name, StringComparison.OrdinalIgnoreCase)) return li;
            return null;
        }

        public static string Safe(string name)
        {
            StringBuilder safe = new StringBuilder();
            foreach (char c in name ?? "") safe.Append(char.IsLetterOrDigit(c) ? c : '_');
            return safe.ToString();
        }

        // the picture to show for a timer: TibiaWiki picture if we have one (and it's on), else the screenshot crop
        public static Bitmap DisplayImage(Zone z)
        {
            Bitmap b = Look.WikiImages ? Wiki.CachedImage(z.Name) : null;
            if (b != null) return b;
            Bitmap crop = LoadImage(z.Icon);
            return crop == null ? null : CleanCrop(crop);
        }

        // screenshot crop without the grey slot background and the item count, so it looks like a wiki picture
        public static Bitmap CleanCrop(Bitmap src)
        {
            int w = src.Width, h = src.Height;
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, w, h);
            src.Dispose();
            Color[,] c = new Color[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) c[x, y] = b.GetPixel(x, y);
            bool[,] clear = new bool[w, h];

            // 1) slot background: flood fill from the border through the slot's dull grey texture
            //    (stops at the item's dark outline, so grey items like flasks stay intact)
            Func<Color, bool> slotLike = col =>
            {
                int mx = Math.Max(col.R, Math.Max(col.G, col.B)), mn = Math.Min(col.R, Math.Min(col.G, col.B));
                return mx - mn < 8 && mx >= 50 && mx <= 82;
            };
            Queue<Point> q = new Queue<Point>();
            for (int x = 0; x < w; x++) { q.Enqueue(new Point(x, 0)); q.Enqueue(new Point(x, h - 1)); }
            for (int y = 0; y < h; y++) { q.Enqueue(new Point(0, y)); q.Enqueue(new Point(w - 1, y)); }
            while (q.Count > 0)
            {
                Point p = q.Dequeue();
                if (p.X < 0 || p.Y < 0 || p.X >= w || p.Y >= h || clear[p.X, p.Y]) continue;
                if (!slotLike(c[p.X, p.Y])) continue;
                clear[p.X, p.Y] = true;
                q.Enqueue(new Point(p.X + 1, p.Y)); q.Enqueue(new Point(p.X - 1, p.Y));
                q.Enqueue(new Point(p.X, p.Y + 1)); q.Enqueue(new Point(p.X, p.Y - 1));
            }

            // 2) the item count ("167") in the bottom right: light grey digits with a black outline
            int top = h * 66 / 100, left = w * 30 / 100;
            bool[,] digit = new bool[w, h];
            for (int y = top; y < h; y++)
                for (int x = left; x < w; x++)
                {
                    Color col = c[x, y];
                    int mx = Math.Max(col.R, Math.Max(col.G, col.B)), mn = Math.Min(col.R, Math.Min(col.G, col.B));
                    if (mx >= 175 && mx - mn < 30) digit[x, y] = true;
                }
            for (int y = top; y < h; y++)
                for (int x = left; x < w; x++)
                {
                    if (digit[x, y] || clear[x, y]) continue;
                    Color col = c[x, y];
                    if (Math.Max(col.R, Math.Max(col.G, col.B)) > 45) continue;
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < w && yy < h && digit[xx, yy] && (dx != 0 || dy != 0)) { near = true; break; }
                        }
                    if (near) digit[x, y] = true; // outline of the digits (marked after, so it doesn't spread)
                }
            // repaint digit pixels from the nearest item pixel above, or clear them over the background
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (!digit[x, y]) continue;
                    int yy = y;
                    while (yy >= 0 && digit[x, yy]) yy--;
                    if (yy < 0 || clear[x, yy]) clear[x, y] = true;
                    else b.SetPixel(x, y, c[x, yy]);
                }

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (clear[x, y]) b.SetPixel(x, y, Color.Transparent);
            return b;
        }

        // saves/updates the icon picture for this item name, returns the file name
        public static string Remember(string name, int seconds, Bitmap crop, string kind)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                string file = Safe(name) + ".png";
                crop.Save(Path.Combine(Folder, file), ImageFormat.Png);

                LearnedIcon li = Find(name);
                if (li == null) { li = new LearnedIcon(); All.Add(li); }
                li.Name = name; li.Seconds = seconds; li.File = file;
                // forget the cached picture so the new one is used
                int idx = All.IndexOf(li);
                LearnedIcon fresh = new LearnedIcon();
                fresh.Name = li.Name; fresh.Seconds = li.Seconds; fresh.File = li.File; fresh.Kind = kind;
                All[idx] = fresh;
                SaveIndex();
                return file;
            }
            catch { return ""; }
        }

        public static Bitmap LoadImage(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            try
            {
                string p = Path.Combine(Folder, file);
                if (!System.IO.File.Exists(p)) return null;
                using (FileStream fs = new FileStream(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image tmp = Image.FromStream(fs))
                    return new Bitmap(tmp);
            }
            catch { return null; }
        }

        // what item is in this area of the screenshot? (null = don't know)
        public static LearnedIcon Recognize(Pix shot, Rectangle area)
        {
            LearnedIcon best = null;
            float bestScore = Matcher.Threshold;
            foreach (LearnedIcon li in All)
            {
                Pix t = li.Pix;
                if (t == null || !Matcher.HasDetail(t)) continue;
                int x0 = Math.Max(0, area.X - t.W / 2), x1 = Math.Min(shot.W - t.W, area.Right - t.W / 2);
                int y0 = Math.Max(0, area.Y - t.H / 2), y1 = Math.Min(shot.H - t.H, area.Bottom - t.H / 2);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float s = Matcher.Score(shot, x, y, t, bestScore);
                        if (s < bestScore && Matcher.CenterOk(shot, x, y, t)) { bestScore = s; best = li; }
                    }
            }
            return best;
        }
    }

    // ======================================================================
    // Pixels + icon matching (finds a learned icon in a screenshot)
    // ======================================================================
    class Pix
    {
        public int W, H;
        public float[] R, G, B;
        public byte[] A;

        public static Pix From(Bitmap src)
        {
            Pix p = new Pix();
            p.W = src.Width; p.H = src.Height;
            int n = p.W * p.H;
            p.R = new float[n]; p.G = new float[n]; p.B = new float[n]; p.A = new byte[n];
            BitmapData d = src.LockBits(new Rectangle(0, 0, p.W, p.H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int stride = d.Stride;
                byte[] buf = new byte[stride * p.H];
                Marshal.Copy(d.Scan0, buf, 0, buf.Length);
                for (int y = 0; y < p.H; y++)
                {
                    int row = y * stride, o = y * p.W;
                    for (int x = 0; x < p.W; x++)
                    {
                        int i = row + x * 4;
                        p.B[o + x] = buf[i]; p.G[o + x] = buf[i + 1]; p.R[o + x] = buf[i + 2]; p.A[o + x] = buf[i + 3];
                    }
                }
            }
            finally { src.UnlockBits(d); }
            return p;
        }

        public Pix Down(int f)
        {
            Pix p = new Pix();
            p.W = W / f; p.H = H / f;
            int n = p.W * p.H;
            p.R = new float[n]; p.G = new float[n]; p.B = new float[n];
            float inv = 1f / (f * f);
            for (int y = 0; y < p.H; y++)
                for (int x = 0; x < p.W; x++)
                {
                    float r = 0, g = 0, b = 0;
                    for (int dy = 0; dy < f; dy++)
                    {
                        int o = (y * f + dy) * W + x * f;
                        for (int dx = 0; dx < f; dx++) { r += R[o + dx]; g += G[o + dx]; b += B[o + dx]; }
                    }
                    int k = y * p.W + x;
                    p.R[k] = r * inv; p.G[k] = g * inv; p.B[k] = b * inv;
                }
            return p;
        }
    }

    static class Matcher
    {
        public const float Threshold = 10f;  // average colour difference (0-255) to count as "same icon"
        public const float CenterThreshold = 9f;

        // the middle of the icon (the item itself, above the count) must match closely too -
        // that's what tells similar-looking potions apart and rejects greyed-out slots
        public static bool CenterOk(Pix img, int ox, int oy, Pix t)
        {
            int x0 = t.W / 4, x1 = t.W * 3 / 4, y0 = t.H / 8, y1 = t.H * 5 / 8;
            double sum = 0; int n = 0;
            for (int ty = y0; ty < y1; ty++)
            {
                int io = (oy + ty) * img.W + ox, to = ty * t.W;
                for (int tx = x0; tx < x1; tx++)
                {
                    int i = io + tx, j = to + tx;
                    sum += Math.Abs(img.R[i] - t.R[j]) + Math.Abs(img.G[i] - t.G[j]) + Math.Abs(img.B[i] - t.B[j]);
                    n++;
                }
            }
            return n > 0 && sum / (3.0 * n) < CenterThreshold;
        }

        // an icon with almost no detail (empty/plain slot) can't be recognized reliably
        public static bool HasDetail(Pix t)
        {
            double mr = 0, mg = 0, mb = 0; int n = t.W * t.H;
            for (int i = 0; i < n; i++) { mr += t.R[i]; mg += t.G[i]; mb += t.B[i]; }
            mr /= n; mg /= n; mb /= n;
            double v = 0;
            for (int i = 0; i < n; i++) v += Math.Abs(t.R[i] - mr) + Math.Abs(t.G[i] - mg) + Math.Abs(t.B[i] - mb);
            return v / (3.0 * n) > 12;
        }

        // ignore the bottom-right corner: that's where Tibia shows the item count (e.g. "168")
        public static bool Ignore(int x, int y, int w, int h)
        {
            return x * 2 >= w && y * 20 >= h * 11;
        }

        // average colour difference of template t placed at (ox, oy); stops early once worse than 'limit'
        public static float Score(Pix img, int ox, int oy, Pix t, float limit)
        {
            int count = 0;
            for (int ty = 0; ty < t.H; ty++)
                for (int tx = 0; tx < t.W; tx++)
                    if (!Ignore(tx, ty, t.W, t.H)) count++;
            if (count == 0) return float.MaxValue;

            double maxSum = (double)limit * 3 * count;
            double sum = 0;
            for (int ty = 0; ty < t.H; ty++)
            {
                int io = (oy + ty) * img.W + ox, to = ty * t.W;
                for (int tx = 0; tx < t.W; tx++)
                {
                    if (Ignore(tx, ty, t.W, t.H)) continue;
                    int i = io + tx, j = to + tx;
                    sum += Math.Abs(img.R[i] - t.R[j]) + Math.Abs(img.G[i] - t.G[j]) + Math.Abs(img.B[i] - t.B[j]);
                }
                if (sum > maxSum) return float.MaxValue;
            }
            return (float)(sum / (3.0 * count));
        }

        // every place the template appears in the image
        public static List<Rectangle> FindAll(Pix img, Pix t)
        {
            List<Rectangle> found = new List<Rectangle>();
            if (t.W < 6 || t.H < 6 || t.W > img.W || t.H > img.H || !HasDetail(t)) return found;

            int f = Math.Min(t.W, t.H) >= 24 ? 4 : 2;
            Pix ci = img.Down(f), ct = t.Down(f);
            float coarseLimit = Threshold * 1.8f;

            // 1) rough search on a smaller copy
            List<KeyValuePair<float, Point>> cands = new List<KeyValuePair<float, Point>>();
            for (int y = 0; y + ct.H <= ci.H; y++)
                for (int x = 0; x + ct.W <= ci.W; x++)
                {
                    float s = Score(ci, x, y, ct, coarseLimit);
                    if (s < coarseLimit) cands.Add(new KeyValuePair<float, Point>(s, new Point(x * f, y * f)));
                }
            cands.Sort((a, b) => a.Key.CompareTo(b.Key));
            if (cands.Count > 600) cands.RemoveRange(600, cands.Count - 600);

            // 2) exact position at full size
            foreach (KeyValuePair<float, Point> c in cands)
            {
                Rectangle rough = new Rectangle(c.Value.X, c.Value.Y, t.W, t.H);
                bool taken = false;
                foreach (Rectangle r in found) if (r.IntersectsWith(rough)) { taken = true; break; }
                if (taken) continue;

                float best = Threshold;
                Point bp = Point.Empty;
                bool ok = false;
                for (int y = c.Value.Y - f; y <= c.Value.Y + f; y++)
                    for (int x = c.Value.X - f; x <= c.Value.X + f; x++)
                    {
                        if (x < 0 || y < 0 || x + t.W > img.W || y + t.H > img.H) continue;
                        float s = Score(img, x, y, t, best);
                        if (s < best && CenterOk(img, x, y, t)) { best = s; bp = new Point(x, y); ok = true; }
                    }
                if (!ok) continue;
                Rectangle hit = new Rectangle(bp.X, bp.Y, t.W, t.H);
                foreach (Rectangle r in found) if (r.IntersectsWith(hit)) { taken = true; break; }
                if (!taken) found.Add(hit);
            }
            return found;
        }
    }

    // ======================================================================
    // Reads the hotkey label Tibia draws in a slot's top-right corner
    // (F7, SF7 = Shift+F7, CF10 = Ctrl+F10, PgUp, ...) from the screenshot.
    // Glyphs are Tibia's small pixel font, 6 pixels high.
    // ======================================================================
    static class HotkeyReader
    {
        static readonly string Chars = "FSC0123456789PUgp";
        static readonly string[][] Glyphs =
        {
            new string[] { "####", "#...", "###.", "##..", "#...", "#..." },   // F
            new string[] { "####", "#..#", "###.", ".###", "...#", "####" },   // S
            new string[] { ".###", "##..", "#...", "#...", "#...", ".###" },   // C
            new string[] { ".##.", "#.##", "#..#", "#..#", "#..#", "###." },   // 0
            new string[] { ".##.", "###.", ".##.", ".##.", ".##.", "####" },   // 1
            new string[] { "###.", "..##", "..##", "..#.", "##..", "####" },   // 2
            new string[] { "###.", "..##", ".##.", "..##", "..##", "###." },   // 3
            new string[] { "..##", ".###", "#.##", "#.##", "####", "..##" },   // 4
            new string[] { "####", "#...", "###.", "..##", "..##", "###." },   // 5
            new string[] { ".###", "##..", "###.", "#..#", "#..#", "####" },   // 6
            new string[] { "####", "..##", "..#.", ".##.", ".#..", "##.." },   // 7
            new string[] { "###.", "#..#", "####", "####", "#..#", "####" },   // 8
            new string[] { "###.", "#.##", "#..#", "####", "..##", "###." },   // 9
            new string[] { "####", "#..#", "#..#", "####", "#...", "#..." },   // P
            new string[] { "#..##", "#..##", "#..##", "#..##", "#..##", "####." }, // U
            new string[] { ".....", ".....", ".####", "##..#", ".#.##", ".####" }, // g
            new string[] { "....", "....", "####", "#..#", "#..#", "###." },   // p
        };

        static readonly System.Text.RegularExpressions.Regex Valid = new System.Text.RegularExpressions.Regex(
            @"^([SC]?)(F(1[0-2]|[1-9])|[0-9])$|^Pg(Up|Dn)$");

        struct Hit { public int X, Y, W, Mis; public char Ch; }

        static bool On(Pix p, int x, int y)
        {
            if (x < 0 || y < 0 || x >= p.W || y >= p.H) return false;
            int i = y * p.W + x;
            float r = p.R[i], g = p.G[i], b = p.B[i];
            float mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            return (r + g + b) / 3f >= 120f && mx - mn < 60f;
        }

        // label text in this slot, or null
        public static string ReadLabel(Pix shot, Rectangle slot)
        {
            int x0 = slot.X + slot.Width * 15 / 100 - 4, y0 = slot.Y - 6;
            int x1 = slot.Right + 8, y1 = slot.Y + slot.Height * 45 / 100;
            List<Hit> hits = new List<Hit>();
            for (int y = y0; y + 6 <= y1; y++)
                for (int x = x0; x < x1; x++)
                    for (int c = 0; c < Glyphs.Length; c++)
                    {
                        string[] t = Glyphs[c];
                        int w = t[0].Length;
                        if (x + w > x1) continue;
                        int mis = 0;
                        for (int ty = 0; ty < 6 && mis <= 3; ty++)
                            for (int tx = 0; tx < w; tx++)
                                if (On(shot, x + tx, y + ty) != (t[ty][tx] == '#')) mis++;
                        if (mis > 3) continue;
                        int side = 0;
                        for (int ty = 0; ty < 6; ty++) { if (On(shot, x - 1, y + ty)) side++; if (On(shot, x + w, y + ty)) side++; }
                        if (side > 3) continue;
                        Hit h = new Hit(); h.X = x; h.Y = y; h.W = w; h.Mis = mis; h.Ch = Chars[c];
                        hits.Add(h);
                    }

            string best = null;
            int bestLen = 0, bestRight = int.MinValue, bestMis = int.MaxValue;
            foreach (Hit start in hits)
            {
                // follow the glyphs to the right on the same row (0-2 px apart)
                StringBuilder sb = new StringBuilder();
                sb.Append(start.Ch);
                Hit cur = start;
                int mis = start.Mis;
                while (true)
                {
                    bool found = false;
                    Hit next = new Hit();
                    foreach (Hit h in hits)
                    {
                        if (h.Y != cur.Y || h.X < cur.X + cur.W || h.X > cur.X + cur.W + 2) continue;
                        if (!found || h.Mis < next.Mis) { next = h; found = true; }
                    }
                    if (!found || sb.Length > 6) break;
                    sb.Append(next.Ch);
                    mis += next.Mis;
                    cur = next;
                }
                string label = sb.ToString();
                if (!Valid.IsMatch(label)) continue;
                int right = cur.X + cur.W;
                bool better = label.Length > bestLen
                    || (label.Length == bestLen && (right > bestRight || (right == bestRight && mis < bestMis)));
                if (better) { best = label; bestLen = label.Length; bestRight = right; bestMis = mis; }
            }
            return best;
        }

        // "SF7" -> F7 + Shift; false if not a key we understand
        public static bool ToKeys(string label, out Keys key, out Keys mods)
        {
            key = Keys.None; mods = Keys.None;
            if (string.IsNullOrEmpty(label)) return false;
            if (label == "PgUp") { key = Keys.PageUp; return true; }
            if (label == "PgDn") { key = Keys.PageDown; return true; }
            string rest = label;
            if (rest.StartsWith("S") && rest.Length > 1) { mods = Keys.Shift; rest = rest.Substring(1); }
            else if (rest.StartsWith("C") && rest.Length > 1) { mods = Keys.Control; rest = rest.Substring(1); }
            if (rest.StartsWith("F") && rest.Length > 1)
            {
                int n;
                if (!int.TryParse(rest.Substring(1), out n) || n < 1 || n > 12) return false;
                key = Keys.F1 + (n - 1);
                return true;
            }
            if (rest.Length == 1 && char.IsDigit(rest[0])) { key = Keys.D0 + (rest[0] - '0'); return true; }
            return false;
        }

        public static bool Read(Pix shot, Rectangle slot, out Keys key, out Keys mods, out string label)
        {
            label = ReadLabel(shot, slot);
            return ToKeys(label, out key, out mods);
        }
    }

    // ======================================================================
    // Where is Tibia? (only asks Windows about the window, never touches the client)
    // ======================================================================
    static class TibiaWindow
    {
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hWnd, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hWnd);

        static IntPtr cachedHwnd = IntPtr.Zero;
        static bool cachedIsTibia;
        static DateTime cachedAt;

        public static IntPtr Foreground { get { return GetForegroundWindow(); } }

        // character name from the window title "Tibia - Name" (null if not logged in)
        public static string Character(IntPtr h)
        {
            if (h == IntPtr.Zero) return null;
            StringBuilder sb = new StringBuilder(256);
            GetWindowText(h, sb, sb.Capacity);
            string t = sb.ToString();
            int i = t.IndexOf(" - ");
            return i > 0 ? t.Substring(i + 3).Trim() : null;
        }

        public static bool IsTibia(IntPtr h)
        {
            if (h == IntPtr.Zero) return false;
            StringBuilder sb = new StringBuilder(256);
            GetWindowText(h, sb, sb.Capacity);
            if (!sb.ToString().StartsWith("Tibia", StringComparison.OrdinalIgnoreCase)) return false;

            // process name check is slower, so remember it for a bit
            if (h == cachedHwnd && (DateTime.UtcNow - cachedAt).TotalSeconds < 5) return cachedIsTibia;
            bool result = false;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                    result = p.ProcessName.Equals("client", StringComparison.OrdinalIgnoreCase);
            }
            catch { }
            cachedHwnd = h; cachedIsTibia = result; cachedAt = DateTime.UtcNow;
            return result;
        }

        // Tibia's game area on screen (Empty if gone or minimized)
        public static Rectangle ClientArea(IntPtr h)
        {
            if (h == IntPtr.Zero || !IsWindow(h) || IsIconic(h)) return Rectangle.Empty;
            RECT r;
            if (!GetClientRect(h, out r)) return Rectangle.Empty;
            POINT p = new POINT();
            if (!ClientToScreen(h, ref p)) return Rectangle.Empty;
            int w = r.Right - r.Left, ht = r.Bottom - r.Top;
            if (w < 50 || ht < 50) return Rectangle.Empty;
            return new Rectangle(p.X, p.Y, w, ht);
        }
    }

    // ======================================================================
    // The countdown box next to a slot. Click-through, never takes focus.
    // In "move" mode it becomes draggable.
    // ======================================================================
    // shared countdown: every box of the same item shows the same timer
    class TimerState
    {
        public DateTime StartUtc, EndUtc, DoneUtc;
        public bool Done, Paused, Warned;
        TimeSpan pausedLeft;

        public void Start(int seconds)
        {
            StartUtc = DateTime.UtcNow;
            EndUtc = StartUtc.AddSeconds(seconds);
            Done = false; Paused = false; Warned = false;
        }

        public void Pause()
        {
            if (Paused || Done) return;
            pausedLeft = EndUtc - DateTime.UtcNow;
            Paused = true;
        }

        public void Resume()
        {
            if (!Paused) return;
            DateTime now = DateTime.UtcNow;
            StartUtc = now - ((EndUtc - StartUtc) - pausedLeft); // keep the progress bar right
            EndUtc = now + pausedLeft;
            Paused = false;
        }

        TimeSpan Left { get { return Paused ? pausedLeft : EndUtc - DateTime.UtcNow; } }

        public TimeSpan PausedLeft { get { return pausedLeft; } set { pausedLeft = value; } }

        public int Remaining
        {
            get { return Math.Max(0, (int)Math.Ceiling(Left.TotalSeconds)); }
        }

        public double Fraction
        {
            get
            {
                double total = (EndUtc - StartUtc).TotalSeconds;
                return total > 0 ? Math.Max(0, Math.Min(1, Left.TotalSeconds / total)) : 0;
            }
        }
    }

    // timer boxes snapped together into one column (same size, move together)
    class Dock
    {
        public string Id = Guid.NewGuid().ToString("N");
        public int X, Y;   // top-left, relative to Tibia's game area
        public int H;      // box height of every member
        public List<string> Members = new List<string>(); // box keys, top to bottom
    }

    // an extra copy of a timer box placed anywhere (per item name)
    class Extra
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name;
        public int X, Y;   // relative to Tibia's game area
        public int H;      // box height (0 = default)
        public bool Track;  // made with "Track a spell / item" (listed on the Timers page)
        public bool Always; // always on screen, shows 0:00 when the spell/item is ready
        public bool Off;    // switched off: no box at all until switched on again

        // spell words / names in any case -> one key ("exori gran ico" and "Annihilation" are the same)
        public static string Canon(string name)
        {
            string n = (name ?? "").Trim();
            DbEntry e = n.Length > 0 ? GameDb.Find(n) : null;
            return (e != null ? e.Name : n).ToLowerInvariant();
        }
    }

    class TimerWindow : Form
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int idx);
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int idx, int val);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const int GWL_EXSTYLE = -20;
        const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8, WS_EX_LAYERED = 0x80000;
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        int appliedAlpha = -1;

        // see-through level, set straight on the window (works together with click-through)
        public void ApplyOpacity()
        {
            if (!IsHandleCreated) return;
            int pct = Math.Max(10, Math.Min(100, Look.Opacity));
            byte a = (byte)Math.Round(pct * 2.55);
            if (a == appliedAlpha) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            if ((ex & WS_EX_LAYERED) == 0) SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED);
            SetLayeredWindowAttributes(Handle, 0, a, 0x2 /* LWA_ALPHA */);
            appliedAlpha = a;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            appliedAlpha = -1;
            ApplyOpacity();
        }
        const uint SWP_NOSIZE = 0x1, SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;

        public Zone Zone;
        public readonly TimerState State;
        public readonly Extra Extra;   // null = the box next to the slot
        public readonly bool Preview;  // placeholder (move mode)
        public bool Dragging;
        public Action<TimerWindow> Dropped, Resized, RightClicked, DragStarted, Moved, Resizing;

        public string Key { get { return Extra != null ? "x:" + Extra.Id : "z:" + Zone.Id; } }

        bool clickThrough = true;
        bool resizing;
        int startH;
        Point startPt, grab;
        readonly Bitmap icon;
        Font font;
        int lastPainted = -1;
        public int PaintKey { get { return lastPainted; } } // changes whenever the box looks different

        static readonly Color Gold = Color.FromArgb(232, 178, 54);
        static readonly Color Orange = Color.FromArgb(240, 130, 40);
        static readonly Color Red = Color.FromArgb(230, 70, 60);

        public const int MinH = 16, MaxH = 200;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST | WS_EX_LAYERED;
                if (clickThrough) cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public TimerWindow(Zone zone, TimerState state, Extra extra, bool preview)
        {
            Zone = zone;
            State = state;
            Extra = extra;
            Preview = preview;
            icon = IconStore.DisplayImage(zone);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(24, 24, 28);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            int h = extra != null && extra.H > 0 ? extra.H : zone.BoxH > 0 ? zone.BoxH : Math.Max(24, Math.Min(90, zone.H));
            ApplyHeight(h);
        }

        public void ApplyHeight(int h)
        {
            h = Math.Max(MinH, Math.Min(MaxH, h));
            if (font != null && Height == h) return;
            Font old = font;
            font = FontFor(h);
            if (old != null) old.Dispose();
            Size = Measure(h, Zone);
            Invalidate();
        }

        public static Font FontFor(int h)
        {
            return new Font("Segoe UI", h * 0.42f, FontStyle.Bold, GraphicsUnit.Pixel);
        }

        // box size for the current Look
        // measuring text is slow-ish and this runs ~60 times a second per column - remember the answers
        static readonly Dictionary<string, Size> measured = new Dictionary<string, Size>();

        public static Size Measure(int h, Zone z)
        {
            string mk = h + "|" + Look.Style + "|" + Look.ShowIcon + "|" + Look.ShowName + "|" + Math.Max(z.Seconds, 600) / 600 + "|" + Zone.TimeText(Math.Max(z.Seconds, 600)).Length + "|" + z.Name;
            Size known;
            if (measured.TryGetValue(mk, out known)) return known;
            if (measured.Count > 500) measured.Clear();
            Size r = MeasureNow(h, z);
            measured[mk] = r;
            return r;
        }

        static Size MeasureNow(int h, Zone z)
        {
            int textW, nameW;
            using (Font f = FontFor(h))
            using (Bitmap b = new Bitmap(1, 1))
            using (Graphics g = Graphics.FromImage(b))
            {
                textW = (int)Math.Ceiling(g.MeasureString(Zone.TimeText(Math.Max(z.Seconds, 600)), f).Width);
                nameW = (int)Math.Ceiling(g.MeasureString(z.Name ?? "", f).Width);
            }
            int iconW = Look.ShowIcon ? h : 4;
            int w;
            if (Look.Style == "bar") w = iconW + Math.Max(nameW + textW + 22, h * 5);
            else if (Look.Style == "boxbar") w = iconW + textW + 14 + (Look.ShowName ? nameW + 8 : 0);
            else w = iconW + textW + 10 + (Look.ShowName ? nameW + 8 : 0);
            return new Size(w, h);
        }

        static bool AltDown { get { return (GetAsyncKeyState(0x12) & 0x8000) != 0; } }
        public bool ClickThrough { get { return clickThrough; } }
        public bool Busy { get { return Dragging || resizing; } }

        int Remaining { get { return Preview ? Zone.Seconds : State.Remaining; } }
        bool Done { get { return !Preview && State.Done; } }

        // repaint only when something visible changed
        public void Tick()
        {
            ApplyOpacity(); // picks up slider changes right away
            double since = (DateTime.UtcNow - State.DoneUtc).TotalMilliseconds;
            int key = Done ? (since < 6000 ? 100000 + (int)(since / 400) : 99999) : Remaining * 2 + (State.Paused ? 1 : 0);
            if (Look.Style == "bar" && !Done && !Preview) key = key * 1000 + (int)(State.Fraction * 999); // smooth bar
            if (key != lastPainted) { lastPainted = key; Invalidate(); }
        }

        public void SetClickThrough(bool on)
        {
            clickThrough = on;
            Cursor = on ? Cursors.Default : Cursors.SizeAll;
            if (!IsHandleCreated) return;
            int ex = GetWindowLong(Handle, GWL_EXSTYLE);
            ex = on ? (ex | WS_EX_TRANSPARENT) : (ex & ~WS_EX_TRANSPARENT);
            SetWindowLong(Handle, GWL_EXSTYLE, ex | WS_EX_LAYERED);
        }

        public void Place(Point p, bool visible)
        {
            if (Dragging || resizing) return;
            if (!visible)
            {
                if (Visible) Hide();
                return;
            }
            bool fresh = !Visible;
            if (fresh)
            {
                Location = p;
                Show();
            }
            // only when it appears / moves, or once a second to stay on top - not on every update
            // (while one of our own windows is in front, only moved - not raised above it)
            bool moved = Location != p;
            if (fresh || moved || ((DateTime.UtcNow - raisedAt).TotalMilliseconds > 1000 && !OwnFront.On))
            {
                raisedAt = DateTime.UtcNow;
                SetWindowPos(Handle, HWND_TOPMOST, p.X, p.Y, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE | SWP_SHOWWINDOW | (OwnFront.On ? 0x0004u : 0u));
            }
        }
        DateTime raisedAt = DateTime.MinValue;

        protected override void OnPaint(PaintEventArgs e)
        {
            PaintTo(e.Graphics);
        }

        // also used for the OBS overlay picture
        public void PaintTo(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            int w = ClientSize.Width, h = ClientSize.Height;

            int rem = Remaining;
            bool paused = !Preview && State.Paused;
            double since = (DateTime.UtcNow - State.DoneUtc).TotalMilliseconds;
            bool blinkOn = Done && (since >= 6000 || ((int)(since / 400) % 2 == 0)); // blink a bit, then stay red
            Color accent = Done ? (blinkOn ? Red : Color.FromArgb(90, 30, 30)) : paused ? Color.FromArgb(150, 150, 150) : rem <= 30 && Look.BarColor.ToArgb() == Gold.ToArgb() ? Orange : Look.BarColor;
            if (Preview) accent = Color.FromArgb(120, 190, 255);
            double frac = Preview ? 1 : State.Fraction;

            string time = Done ? "0:00" : (paused ? "II " : "") + Zone.TimeText(rem);
            Color textColor = Done ? (blinkOn ? Red : Color.FromArgb(200, 120, 120)) : Color.White;
            Draw(g, w, h, icon, Zone.Name, time, frac, accent, textColor, !Done && !Preview, Extra != null, font);
        }

        // shared by the in-game box and the preview in the TibiaTimers window
        public static void Draw(Graphics g, int w, int h, Bitmap icon, string name, string time, double frac,
                                Color accent, Color textColor, bool showProgress, bool thinBorder, Font font)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            bool boxbar = Look.Style == "boxbar";
            g.Clear(boxbar ? Color.Black : Color.FromArgb(24, 24, 28));
            name = name ?? "";

            // draining to the right = everything mirrored: picture on the right, text next to it
            bool mirror = Look.DrainRight;
            int x = 4;            // left edge of the text area
            int right = w;        // right edge of the text area
            if (Look.ShowIcon)
            {
                if (mirror) { x = 0; right = w - h - 2; }
                else x = h + 2;
            }
            else if (mirror) { x = 0; right = w - 4; }

            // compact box with countdown bar: the colour drains towards black - only beside the picture, never under it
            if (boxbar && showProgress)
                using (SolidBrush fb = new SolidBrush(Color.FromArgb(215, accent)))
                {
                    int l = mirror ? 0 : (Look.ShowIcon ? h : 0), r = mirror ? (Look.ShowIcon ? w - h : w) : w;
                    int full = r - l, bw = (int)Math.Round(full * frac);
                    g.FillRectangle(fb, mirror ? r - bw : l, 0, bw, h);
                }

            if (Look.ShowIcon)
            {
                int pad = 3, sz = h - 2 * pad;
                if (Look.IconShape == "small") { int s2 = (int)(sz * 0.72); pad += (sz - s2) / 2; sz = s2; }
                Rectangle ir = new Rectangle(mirror ? w - pad - sz : pad, pad, sz, sz);
                if (Look.IconShape == "round")
                {
                    // own round version: the picture in a circle with a thin ring in the bar colour
                    Rectangle cr = new Rectangle(ir.X + 1, ir.Y + 1, ir.Width - 2, ir.Height - 2);
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(14, 14, 16))) g.FillEllipse(bg, cr);
                    if (icon != null)
                        using (GraphicsPath cp = new GraphicsPath())
                        {
                            cp.AddEllipse(cr);
                            GraphicsState gs = g.Save();
                            g.SetClip(cp);
                            g.InterpolationMode = InterpolationMode.NearestNeighbor;
                            g.PixelOffsetMode = PixelOffsetMode.Half;
                            int inset = Math.Max(1, cr.Width / 10); // zoom a little so the round crop shows the symbol, not the frame
                            g.DrawImage(icon, new Rectangle(cr.X - inset, cr.Y - inset, cr.Width + 2 * inset, cr.Height + 2 * inset));
                            g.Restore(gs);
                        }
                    using (Pen ring = new Pen(Color.FromArgb(200, accent), Math.Max(1.5f, h / 22f))) g.DrawEllipse(ring, cr);
                }
                else if (icon != null)
                {
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(icon, ir);
                    g.PixelOffsetMode = PixelOffsetMode.Default;
                }
                else using (SolidBrush b = new SolidBrush(Color.FromArgb(60, 60, 66))) g.FillRectangle(b, ir);
            }

            using (SolidBrush tb = new SolidBrush(textColor))
            {
                SizeF ts = g.MeasureString(time, font);
                float ty = (h - ts.Height) / 2f;
                if (Look.Style == "bar")
                {
                    if (showProgress)
                        using (SolidBrush fb = new SolidBrush(Color.FromArgb(110, accent)))
                        {
                            int left = mirror ? 2 : x, full = (mirror ? right : w - 2) - left, bw = (int)(full * frac);
                            g.FillRectangle(fb, mirror ? left + full - bw : left, 2, bw, h - 4);
                        }
                    SizeF ns = g.MeasureString(name, font);
                    if (mirror)
                    {
                        g.DrawString(name, font, Brushes.White, right - ns.Width - 4, ty);
                        g.DrawString(time, font, tb, 6, ty);
                    }
                    else
                    {
                        g.DrawString(name, font, Brushes.White, x + 4, ty);
                        g.DrawString(time, font, tb, w - ts.Width - 6, ty);
                    }
                }
                else
                {
                    float nameX = 0, timeX;
                    SizeF ns = Look.ShowName ? g.MeasureString(name, font) : SizeF.Empty;
                    int barL, barR;
                    if (!mirror)
                    {
                        if (Look.ShowName) { nameX = x + 2; x += (int)ns.Width + 8; }
                        timeX = x + 2;
                        barL = x; barR = w;
                    }
                    else
                    {
                        // right to left: [time][name][picture]
                        float cx = right;
                        if (Look.ShowName) { nameX = cx - ns.Width - 2; cx = nameX - 6; }
                        timeX = cx - ts.Width - 2;
                        barL = 0; barR = (int)Math.Ceiling(timeX + ts.Width + 4);
                    }
                    if (Look.ShowName)
                    {
                        if (boxbar) g.DrawString(name, font, Brushes.Black, nameX + 1, (h - ns.Height) / 2f + 1);
                        g.DrawString(name, font, Brushes.Gainsboro, nameX, (h - ns.Height) / 2f);
                    }
                    if (boxbar) g.DrawString(time, font, Brushes.Black, timeX + 1, ty + 1); // shadow, readable on any colour
                    g.DrawString(time, font, tb, timeX, ty);
                    if (showProgress && !boxbar)
                        using (SolidBrush pb = new SolidBrush(accent))
                        {
                            int full = barR - barL, bw = (int)(full * frac);
                            g.FillRectangle(pb, mirror ? barL + full - bw : barL, h - 3, bw, 3);
                        }
                }
            }

            using (Pen p = new Pen(accent, thinBorder ? 1.5f : 2f))
                g.DrawRectangle(p, 1, 1, w - 2, h - 2);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (clickThrough) return;
            if (e.Button == MouseButtons.Right)
            {
                if (RightClicked != null) RightClicked(this);
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            Capture = true;
            if (AltDown)
            {
                resizing = true;          // Alt + drag = resize
                startH = Height;
                startPt = Cursor.Position;
                return;
            }
            Dragging = true;              // Ctrl (or move mode) + drag = move
            grab = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
            if (DragStarted != null) DragStarted(this);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point c = Cursor.Position;
            if (resizing)
            {
                int delta = ((c.X - startPt.X) + (c.Y - startPt.Y)) / 2;
                ApplyHeight(startH + delta);
                if (Resizing != null) Resizing(this); // docked: the whole column follows live
                return;
            }
            if (!Dragging) return;
            Location = new Point(c.X - grab.X, c.Y - grab.Y);
            if (Moved != null) Moved(this);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;
            Capture = false;
            if (resizing)
            {
                resizing = false;
                if (Resized != null) Resized(this);
                return;
            }
            if (!Dragging) return;
            Dragging = false;
            if (Dropped != null) Dropped(this);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (icon != null) icon.Dispose();
            if (font != null) font.Dispose();
            base.OnFormClosed(e);
        }
    }

    // ======================================================================
    // Add / edit one slot
    // ======================================================================
    class ZoneDialog : Form
    {
        public bool DeleteRequested;
        readonly Zone zone;
        readonly PictureBox pic;
        Label wikiNote;

        // fills duration + type + picture from TibiaWiki (in the background)
        void LookUpWiki(Button btn)
        {
            string name = nameBox.Text.Trim();
            if (name.Length == 0) { wikiNote.Text = "type a name first"; return; }
            btn.Enabled = false;
            wikiNote.Text = "looking up...";
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                WikiInfo info = null;
                string err = null;
                try { info = Wiki.Lookup(name); } catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        btn.Enabled = true;
                        if (info == null) { wikiNote.Text = err != null ? "couldn't reach TibiaWiki" : "not found on TibiaWiki"; return; }
                        List<string> got = new List<string>();
                        if (info.Seconds > 0) { minBox.Value = Math.Min(999, info.Seconds / 60); secBox.Value = info.Seconds % 60; got.Add(Zone.TimeText(info.Seconds)); }
                        itemRadio.Checked = !info.IsSpell; spellRadio.Checked = info.IsSpell;
                        got.Add(info.IsSpell ? "spell" : "item");
                        if (info.ImageFile.Length > 0)
                        {
                            Bitmap b = IconStore.LoadImage(info.ImageFile);
                            if (b != null) { pic.Image = b; pic.BackColor = Color.Black; got.Add("picture"); }
                        }
                        wikiNote.Text = (info.Title != name ? info.Title + ": " : "") + string.Join(", ", got.ToArray());
                    }));
                }
                catch { }
            });
        }
        readonly ComboBox nameBox;
        readonly NumericUpDown minBox, secBox;
        readonly CheckBox clickBox, restartBox, keepBox, boxBox;
        readonly SoundPicker soundPick, warnPick;
        readonly CheckBox multiBox;
        readonly ComboBox[] actName = new ComboBox[3];
        readonly NumericUpDown[] actSec = new NumericUpDown[3];
        readonly CheckBox[] actSpell = new CheckBox[3];
        readonly NumericUpDown warnBox;
        readonly RadioButton itemRadio, spellRadio;
        readonly Label keyLbl;
        Keys key, mods;

        public ZoneDialog(Zone z, Bitmap preview, bool isNew, string recognizedNote)
        {
            zone = z;
            key = z.Key; mods = z.Mods;

            Text = isNew ? "TibiaTimers - New timer" : "TibiaTimers - Edit timer";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Padding = new Padding(14);

            // icon preview
            pic = new PictureBox();
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.Size = new Size(64, 64);
            pic.BackColor = Color.FromArgb(30, 30, 34);
            Bitmap wikiPic = Look.WikiImages ? Wiki.CachedImage(z.Name) : null;
            if (wikiPic != null) { pic.Image = wikiPic; pic.BackColor = Color.Black; }
            else if (preview != null) pic.Image = preview;
            pic.Margin = new Padding(3, 3, 12, 10);
            t.Controls.Add(pic, 0, 0);

            Label hint = new Label();
            hint.AutoSize = true;
            hint.MaximumSize = new Size(300, 0);
            hint.Text = (recognizedNote ?? "") + "Pick an item or type any name, then set how long the timer runs.\n\nUse it with a Tibia hotkey? Set the same key below - otherwise only clicking the slot starts it.";
            hint.Margin = new Padding(3, 3, 3, 10);
            t.Controls.Add(hint, 1, 0);

            // name
            t.Controls.Add(MakeLabel("Item"), 0, 1);
            nameBox = new ComboBox();
            nameBox.DropDownStyle = ComboBoxStyle.DropDown;
            nameBox.Width = 200;
            List<string> names = new List<string>();
            foreach (LearnedIcon li in IconStore.All) if (!names.Contains(li.Name)) names.Add(li.Name);
            foreach (string[] p in IconStore.Presets) if (!names.Contains(p[0])) names.Add(p[0]);
            nameBox.Items.AddRange(names.ToArray());
            nameBox.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            nameBox.AutoCompleteSource = AutoCompleteSource.CustomSource;
            nameBox.AutoCompleteCustomSource.AddRange(GameDb.Suggestions());
            nameBox.AutoCompleteCustomSource.AddRange(names.ToArray());
            nameBox.Text = z.Name;
            nameBox.SelectedIndexChanged += (s, e) => FillDuration(nameBox.Text);
            nameBox.Leave += (s, e) => { if (isNew) FillDuration(nameBox.Text); };
            FlowLayoutPanel nameRow = new FlowLayoutPanel();
            nameRow.AutoSize = true;
            nameRow.WrapContents = false;
            Button wikiBtn = new Button();
            wikiBtn.Text = "TibiaWiki";
            wikiBtn.AutoSize = true;
            wikiBtn.Click += (s, e) => LookUpWiki(wikiBtn);
            nameRow.Controls.Add(nameBox);
            nameRow.Controls.Add(wikiBtn);
            wikiNote = MakeLabel("");
            nameRow.Controls.Add(wikiNote);
            t.Controls.Add(nameRow, 1, 1);

            // duration
            t.Controls.Add(MakeLabel("Duration"), 0, 2);
            FlowLayoutPanel dur = new FlowLayoutPanel();
            dur.AutoSize = true;
            dur.WrapContents = false;
            minBox = new NumericUpDown();
            minBox.Minimum = 0; minBox.Maximum = 999; minBox.Width = 70;
            minBox.Value = Math.Min(999, z.Seconds / 60);
            secBox = new NumericUpDown();
            secBox.Minimum = 0; secBox.Maximum = 59; secBox.Width = 60;
            secBox.Value = z.Seconds % 60;
            dur.Controls.Add(minBox);
            dur.Controls.Add(MakeLabel("min"));
            dur.Controls.Add(secBox);
            dur.Controls.Add(MakeLabel("sec"));
            t.Controls.Add(dur, 1, 2);

            // type
            t.Controls.Add(MakeLabel("Type"), 0, 6);
            FlowLayoutPanel kindRow = new FlowLayoutPanel();
            kindRow.AutoSize = true;
            kindRow.WrapContents = false;
            itemRadio = new RadioButton(); itemRadio.Text = "Item"; itemRadio.AutoSize = true;
            spellRadio = new RadioButton(); spellRadio.Text = "Spell"; spellRadio.AutoSize = true;
            itemRadio.Checked = !z.IsSpell; spellRadio.Checked = z.IsSpell;
            kindRow.Controls.Add(itemRadio);
            kindRow.Controls.Add(spellRadio);
            t.Controls.Add(kindRow, 1, 6);

            // triggers
            t.Controls.Add(MakeLabel("Start when"), 0, 3);
            clickBox = new CheckBox();
            clickBox.AutoSize = true;
            clickBox.Text = "I click this slot";
            clickBox.Checked = z.OnClick;
            t.Controls.Add(clickBox, 1, 3);

            t.Controls.Add(new Label(), 0, 4);
            FlowLayoutPanel keyRow = new FlowLayoutPanel();
            keyRow.AutoSize = true;
            keyRow.WrapContents = false;
            keyLbl = MakeLabel("");
            Button setKey = new Button();
            setKey.Text = "Set key...";
            setKey.AutoSize = true;
            setKey.Click += (s, e) => PickKey();
            Button clearKey = new Button();
            clearKey.Text = "No key";
            clearKey.AutoSize = true;
            clearKey.Click += (s, e) => { key = Keys.None; mods = Keys.None; UpdateKeyLabel(); };
            keyRow.Controls.Add(keyLbl);
            keyRow.Controls.Add(setKey);
            keyRow.Controls.Add(clearKey);
            t.Controls.Add(keyRow, 1, 4);
            UpdateKeyLabel();

            restartBox = new CheckBox();
            restartBox.AutoSize = true;
            restartBox.Text = "Using it again restarts the timer";
            restartBox.Checked = z.Restart;
            restartBox.Margin = new Padding(3, 8, 3, 3);
            t.Controls.Add(new Label(), 0, 5);
            t.Controls.Add(restartBox, 1, 5);

            // buttons
            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.AutoSize = true; cancel.MinimumSize = new Size(90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Button ok = new Button(); ok.Text = "Save"; ok.AutoSize = true; ok.MinimumSize = new Size(90, 30);
            ok.Click += (s, e) => { if (Apply()) { DialogResult = DialogResult.OK; } };
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            if (!isNew)
            {
                Button del = new Button(); del.Text = "Delete"; del.AutoSize = true; del.MinimumSize = new Size(90, 30);
                del.Click += (s, e) => { DeleteRequested = true; DialogResult = DialogResult.OK; };
                buttons.Controls.Add(del);
            }
            keepBox = new CheckBox();
            keepBox.AutoSize = true;
            keepBox.Text = "Keep showing at 0:00 as a reminder until I use it again";
            keepBox.Checked = z.KeepAtZero;
            t.Controls.Add(new Label(), 0, 7);
            t.Controls.Add(keepBox, 1, 7);

            boxBox = new CheckBox();
            boxBox.AutoSize = true;
            boxBox.Text = "Show the timer box next to this slot";
            boxBox.Checked = !z.HideBox;
            boxBox.Margin = new Padding(3, 3, 3, 14);
            t.Controls.Add(new Label(), 0, 8);
            t.Controls.Add(boxBox, 1, 8);

            t.Controls.Add(MakeLabel("Sound at 0:00"), 0, 9);
            soundPick = new SoundPicker(z.Sound, true);
            soundPick.Volume = () => App.CurrentVolume;
            t.Controls.Add(soundPick, 1, 9);

            t.Controls.Add(MakeLabel("Warning"), 0, 10);
            FlowLayoutPanel warnRow = new FlowLayoutPanel();
            warnRow.AutoSize = true;
            warnRow.WrapContents = false;
            warnBox = new NumericUpDown();
            warnBox.Minimum = 0; warnBox.Maximum = 3600; warnBox.Width = 70;
            warnBox.Value = Math.Min(3600, z.WarnSec);
            warnPick = new SoundPicker(z.WarnSound, false);
            warnPick.Volume = () => App.CurrentVolume;
            warnRow.Controls.Add(warnBox);
            warnRow.Controls.Add(MakeLabel("sec before the end (0 = off)"));
            warnRow.Controls.Add(warnPick);
            t.Controls.Add(warnRow, 1, 10);

            if (z.KeyOnly)
            {
                clickBox.Checked = false; clickBox.Enabled = false;
                boxBox.Checked = true; boxBox.Enabled = false;
            }

            // multi action
            multiBox = new CheckBox();
            multiBox.AutoSize = true;
            multiBox.Text = "Multi action - Tibia uses the first one that isn't on cooldown";
            multiBox.Checked = z.Multi;
            multiBox.Margin = new Padding(3, 12, 3, 3);
            t.Controls.Add(MakeLabel("Multi action"), 0, 11);
            t.Controls.Add(multiBox, 1, 11);
            TableLayoutPanel ma = new TableLayoutPanel();
            ma.AutoSize = true;
            ma.ColumnCount = 3;
            List<Zone.MultiAction> acts = z.ActionList;
            for (int i = 0; i < 3; i++)
            {
                ComboBox cb = new ComboBox();
                cb.Width = 200;
                cb.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                cb.AutoCompleteSource = AutoCompleteSource.CustomSource;
                cb.AutoCompleteCustomSource.AddRange(GameDb.Suggestions());
                NumericUpDown sec = new NumericUpDown();
                sec.Minimum = 1; sec.Maximum = 86400; sec.Width = 70;
                CheckBox sp = new CheckBox(); sp.Text = "spell"; sp.AutoSize = true;
                if (i < acts.Count) { cb.Text = acts[i].Name; sec.Value = Math.Min(86400, acts[i].Seconds); sp.Checked = acts[i].IsSpell; }
                else sec.Value = 2;
                ComboBox cbc = cb; NumericUpDown secc = sec; CheckBox spc = sp;
                EventHandler fill = (s2, e2) =>
                {
                    DbEntry d = GameDb.Find(cbc.Text);
                    if (d == null) return;
                    if (cbc.Text != d.Name) cbc.Text = d.Name;
                    secc.Value = Math.Min(86400, Math.Max(1, d.Shown));
                    spc.Checked = d.IsSpell;
                };
                cb.Leave += fill;
                cb.SelectedIndexChanged += fill;
                Label num = MakeLabel((i + 1) + ".");
                FlowLayoutPanel cell = new FlowLayoutPanel(); cell.AutoSize = true; cell.WrapContents = false;
                cell.Controls.Add(num); cell.Controls.Add(cb); cell.Controls.Add(sec); cell.Controls.Add(MakeLabel("s")); cell.Controls.Add(sp);
                ma.Controls.Add(cell, 0, i);
                actName[i] = cb; actSec[i] = sec; actSpell[i] = sp;
            }
            t.Controls.Add(new Label(), 0, 12);
            t.Controls.Add(ma, 1, 12);
            ma.Enabled = multiBox.Checked;
            multiBox.CheckedChanged += (s, e) => ma.Enabled = multiBox.Checked;

            t.Controls.Add(buttons, 0, 13);
            t.SetColumnSpan(buttons, 2);

            Controls.Add(t);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        static Label MakeLabel(string text)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.Margin = new Padding(3, 7, 6, 3);
            return l;
        }

        void FillDuration(string name)
        {
            LearnedIcon li = IconStore.Find(name);
            int sec = -1;
            DbEntry db = GameDb.Find(name);
            if (db != null)
            {
                sec = db.Shown;
                itemRadio.Checked = !db.IsSpell; spellRadio.Checked = db.IsSpell;
                if (nameBox.Text.Trim() != db.Name) nameBox.Text = db.Name; // words -> spell name
            }
            else if (li != null) { sec = li.Seconds; itemRadio.Checked = li.Kind != "spell"; spellRadio.Checked = li.Kind == "spell"; }
            else foreach (string[] p in IconStore.Presets)
                    if (string.Equals(p[0], name, StringComparison.OrdinalIgnoreCase)) sec = int.Parse(p[1]);
            if (sec <= 0) return;
            minBox.Value = Math.Min(999, sec / 60);
            secBox.Value = sec % 60;
        }

        void PickKey()
        {
            using (HotkeyForm f = new HotkeyForm(key == Keys.None ? "none" : new KeysConverter().ConvertToString(key | mods)))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    key = f.PickedKey;
                    mods = f.PickedMods;
                    UpdateKeyLabel();
                }
            }
        }

        void UpdateKeyLabel()
        {
            keyLbl.Text = "I press: " + (key == Keys.None ? "(no key)" : new KeysConverter().ConvertToString(key | mods));
        }

        bool Apply()
        {
            string name = nameBox.Text.Trim();
            int secs = (int)minBox.Value * 60 + (int)secBox.Value;
            if (name.Length == 0) { MessageBox.Show(this, "Give the timer a name.", "TibiaTimers"); return false; }
            if (secs < 1) { MessageBox.Show(this, "Set a duration.", "TibiaTimers"); return false; }
            if (!clickBox.Checked && key == Keys.None)
            {
                MessageBox.Show(this, "Pick at least one way to start it: clicking the slot, or a key.", "TibiaTimers");
                return false;
            }
            zone.Name = name;
            zone.Seconds = secs;
            zone.OnClick = clickBox.Checked;
            zone.Key = key;
            zone.Mods = mods;
            zone.Restart = restartBox.Checked;
            zone.Kind = spellRadio.Checked ? "spell" : "item";
            zone.KeepAtZero = keepBox.Checked;
            zone.HideBox = !boxBox.Checked;
            zone.Sound = soundPick.Value;
            zone.WarnSec = (int)warnBox.Value;
            zone.WarnSound = warnPick.Value;
            zone.Multi = multiBox.Checked;
            List<Zone.MultiAction> acts = new List<Zone.MultiAction>();
            for (int i = 0; i < 3; i++)
            {
                string an = actName[i].Text.Trim();
                if (an.Length == 0) continue;
                DbEntry d = GameDb.Find(an);
                Zone.MultiAction a = new Zone.MultiAction();
                a.Name = d != null ? d.Name : an;
                a.Seconds = (int)actSec[i].Value;
                a.IsSpell = actSpell[i].Checked;
                acts.Add(a);
            }
            if (zone.Multi && acts.Count == 0)
            {
                MessageBox.Show(this, "Add at least one action for the multi action (in Tibia's order).", "TibiaTimers");
                return false;
            }
            zone.Actions = Zone.JoinActions(acts);
            return true;
        }
    }

    // ======================================================================
    // Setup: a Tibia screenshot where you draw boxes around your slots
    // ======================================================================
    class SetupForm : Form
    {
        readonly Bitmap shot;
        Pix shotPix;
        public List<Zone> Zones;          // working copy, saved by the caller on OK
        bool discard;
        Label status;
        List<Rectangle> slots;            // every slot Tibia drew on this screenshot

        List<Rectangle> Slots
        {
            get { if (slots == null) slots = GameDb.FindSlots(ShotPix); return slots; }
        }

        // the real slot under a hand-drawn box (or the box itself)
        Rectangle SnapToSlot(Rectangle sr)
        {
            Rectangle best = sr;
            int bestArea = 0;
            foreach (Rectangle r in Slots)
            {
                Rectangle i = Rectangle.Intersect(r, sr);
                int a = i.Width * i.Height;
                if (a > bestArea && a * 2 >= r.Width * r.Height) { bestArea = a; best = r; }
            }
            return best;
        }

        // fills name / time / type / hotkey / multi action for a slot; returns a note for the dialog
        string Describe(Zone z, Rectangle slot)
        {
            string note = "";
            DbEntry db = GameDb.Identify(ShotPix, slot);
            if (db != null)
            {
                z.Name = db.Name; z.Seconds = db.Shown; z.Kind = db.IsSpell ? "spell" : "item";
                note += "Recognized: " + db.Name + (db.IsSpell ? "  (cooldown " + Zone.TimeText(db.Cooldown) + ")" : "") + "\n\n";
            }
            else
            {
                LearnedIcon known = IconStore.Recognize(ShotPix, slot);
                if (known != null) { z.Name = known.Name; z.Seconds = known.Seconds; z.Kind = known.Kind; note += "Recognized: " + known.Name + "\n\n"; }
            }
            Keys hk, hm; string label;
            if (HotkeyReader.Read(ShotPix, slot, out hk, out hm, out label)) { z.Key = hk; z.Mods = hm; note += "Hotkey read from the slot: " + label + "\n\n"; }
            if (GameDb.IsMultiAction(ShotPix, slot))
            {
                z.Multi = true;
                if (z.Name.Length > 0)
                {
                    Zone.MultiAction a = new Zone.MultiAction();
                    a.Name = z.Name; a.Seconds = z.Seconds; a.IsSpell = z.IsSpell;
                    z.Actions = Zone.JoinActions(new List<Zone.MultiAction> { a });
                }
                note += "This is a multi action: add the other actions in the same order as in Tibia.\n\n";
            }
            return note;
        }

        // finds every slot with a known spell / item (or a multi action) and adds it
        void FindAll()
        {
            int missing = 0;
            foreach (DbEntry e in GameDb.All) if (!GameDb.HasImage(e)) missing++;
            if (missing > 20)
            {
                status.Text = "Downloading spell & item pictures from TibiaWiki (once)...";
                UseWaitCursor = true;
                System.Threading.ThreadPool.QueueUserWorkItem(_ =>
                {
                    GameDb.DownloadImages((done, total) =>
                    {
                        if (done % 10 == 0 || done == total)
                            try { BeginInvoke((Action)(() => status.Text = "Downloading spell & item pictures from TibiaWiki (once)...  " + done + " / " + total)); } catch { }
                    });
                    try { BeginInvoke((Action)(() => { UseWaitCursor = false; FindAllNow(); })); } catch { }
                });
                return;
            }
            FindAllNow();
        }

        void FindAllNow()
        {
            status.Text = "Looking at every slot...";
            Cursor = Cursors.WaitCursor;
            List<string> added = new List<string>();
            try
            {
                foreach (Rectangle slot in Slots)
                {
                    bool taken = false;
                    foreach (Zone ez in Zones)
                        if (!ez.KeyOnly && ez.RectIn(ShotSize).IntersectsWith(slot)) { taken = true; break; }
                    if (taken) continue;
                    Zone z = new Zone();
                    z.Name = "";
                    Describe(z, slot);
                    if (z.Name.Length == 0 && !z.Multi) continue; // empty or unknown slot
                    if (z.Name.Length == 0) z.Name = "Multi action";
                    z.X = slot.X; z.Y = slot.Y; z.W = slot.Width; z.H = slot.Height;
                    z.RefW = shot.Width; z.RefH = shot.Height;
                    z.AnchorRight = slot.X + slot.Width / 2 > shot.Width / 2;
                    z.AnchorBottom = slot.Y + slot.Height / 2 > shot.Height / 2;
                    using (Bitmap crop = shot.Clone(slot, PixelFormat.Format32bppArgb))
                        z.Icon = IconStore.Remember(z.Name, z.Seconds, crop, z.Kind);
                    Zones.Add(z);
                    added.Add(z.Name + (z.Key != Keys.None ? "  [" + z.KeyName + "]" : "") + (z.Multi ? "  (multi action)" : ""));
                }
            }
            finally { Cursor = Cursors.Default; }
            canvas.Invalidate();
            status.Text = "Found " + added.Count + " slot(s). Click a box to check / edit it, right-click to delete.";
            MessageBox.Show(this, added.Count == 0 ? "No new slots with known spells or items found." :
                "Added " + added.Count + " slot(s):\n\n" + string.Join("\n", added.ToArray()) +
                "\n\nMulti actions: click them and add the other actions (Tibia's order).\nRight-click anything you don't want.",
                "TibiaTimers", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        readonly Canvas canvas;
        Point dragStart;
        Rectangle dragRect = Rectangle.Empty;
        bool dragging;

        static readonly Pen ZonePen = new Pen(Color.FromArgb(232, 178, 54), 2f);
        static readonly Pen DragPen = new Pen(Color.FromArgb(120, 190, 255), 2f);
        static readonly Font LabelFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        static readonly SolidBrush Pill = new SolidBrush(Color.FromArgb(210, 20, 20, 24));

        class Canvas : Panel
        {
            public Canvas() { DoubleBuffered = true; ResizeRedraw = true; }
        }

        public SetupForm(Bitmap screenshot, List<Zone> zones, string fileName)
        {
            shot = screenshot;
            Zones = new List<Zone>();
            foreach (Zone z in zones) Zones.Add(z.Clone());

            Text = "TibiaTimers - Set up timers  (" + fileName + ")";
            WindowState = FormWindowState.Maximized;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.FromArgb(18, 18, 20);
            KeyPreview = true;

            FlowLayoutPanel bar = new FlowLayoutPanel();
            bar.Dock = DockStyle.Top;
            bar.AutoSize = true;
            bar.Padding = new Padding(8, 6, 8, 6);
            bar.BackColor = Color.FromArgb(34, 34, 38);

            Button save = MakeButton("Save && close");
            save.Click += (s, e) => { DialogResult = DialogResult.OK; };
            Button auto = MakeButton("\u2728 Find all slots");
            auto.Click += (s, e) => FindAll();
            Button hot = MakeButton("Read hotkeys");
            hot.Click += (s, e) => ReadHotkeys(true, true);
            Button cancel = MakeButton("Discard changes");
            cancel.Click += (s, e) => { discard = true; DialogResult = DialogResult.Cancel; };

            Label info = new Label();
            info.AutoSize = true;
            info.ForeColor = Color.Gainsboro;
            info.Margin = new Padding(14, 9, 3, 3);
            info.Text = "Find all slots does everything automatically - or drag a box around one slot.   Click a box to edit, right-click to delete.";
            status = info;

            bar.Controls.Add(save);
            bar.Controls.Add(auto);
            bar.Controls.Add(hot);
            bar.Controls.Add(cancel);
            bar.Controls.Add(info);

            canvas = new Canvas();
            canvas.Dock = DockStyle.Fill;
            canvas.BackColor = Color.Black;
            canvas.Cursor = Cursors.Cross;
            canvas.Paint += OnCanvasPaint;
            canvas.MouseDown += OnCanvasDown;
            canvas.MouseMove += OnCanvasMove;
            canvas.MouseUp += OnCanvasUp;

            Controls.Add(canvas);
            Controls.Add(bar);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            FormClosing += (s, e) => { if (!discard) DialogResult = DialogResult.OK; }; // closing = save
            Shown += (s, e) => ReadHotkeys(false, false); // fill in keys for slots that don't have one

        }

        static Button MakeButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.MinimumSize = new Size(0, 30);
            b.FlatStyle = FlatStyle.System;
            b.Margin = new Padding(3);
            return b;
        }

        Pix ShotPix
        {
            get { if (shotPix == null) shotPix = Pix.From(shot); return shotPix; }
        }

        // ---- screenshot <-> canvas coordinates ----
        float ViewScale { get { return Math.Min((float)canvas.ClientSize.Width / shot.Width, (float)canvas.ClientSize.Height / shot.Height); } }
        PointF Offset
        {
            get
            {
                float s = ViewScale;
                return new PointF((canvas.ClientSize.Width - shot.Width * s) / 2f, (canvas.ClientSize.Height - shot.Height * s) / 2f);
            }
        }
        Rectangle ToCanvas(Rectangle r)
        {
            float s = ViewScale; PointF o = Offset;
            return new Rectangle((int)(o.X + r.X * s), (int)(o.Y + r.Y * s), (int)Math.Ceiling(r.Width * s), (int)Math.Ceiling(r.Height * s));
        }
        Point ToShot(Point p)
        {
            float s = ViewScale; PointF o = Offset;
            return new Point((int)Math.Round((p.X - o.X) / s), (int)Math.Round((p.Y - o.Y) / s));
        }
        Size ShotSize { get { return new Size(shot.Width, shot.Height); } }

        Zone HitTest(Point canvasPt)
        {
            for (int i = Zones.Count - 1; i >= 0; i--)
                if (!Zones[i].KeyOnly && ToCanvas(Zones[i].RectIn(ShotSize)).Contains(canvasPt)) return Zones[i];
            return null;
        }

        void OnCanvasPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = ViewScale >= 1f ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            float s = ViewScale; PointF o = Offset;
            g.DrawImage(shot, o.X, o.Y, shot.Width * s, shot.Height * s);
            g.PixelOffsetMode = PixelOffsetMode.Default;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            foreach (Zone z in Zones)
            {
                if (z.KeyOnly) continue;
                Rectangle r = ToCanvas(z.RectIn(ShotSize));
                g.DrawRectangle(ZonePen, r);
                string label = (z.Multi ? "[MA] " : "") + z.Name + "  " + Zone.TimeText(z.Seconds) + (z.Key != Keys.None ? "  [" + z.KeyName + "]" : "");
                SizeF sz = g.MeasureString(label, LabelFont);
                RectangleF lr = new RectangleF(r.X, r.Bottom + 3, sz.Width + 8, sz.Height + 2);
                g.FillRectangle(Pill, lr);
                g.DrawString(label, LabelFont, Brushes.White, lr.X + 4, lr.Y + 1);
            }
            if (dragging && dragRect.Width > 0 && dragRect.Height > 0)
                g.DrawRectangle(DragPen, dragRect);
        }

        void OnCanvasDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                Zone z = HitTest(e.Location);
                if (z != null && MessageBox.Show(this, "Delete the timer \"" + z.Name + "\"?", "TibiaTimers",
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    Zones.Remove(z);
                    canvas.Invalidate();
                }
                return;
            }
            if (e.Button != MouseButtons.Left) return;
            dragging = true;
            dragStart = e.Location;
            dragRect = Rectangle.Empty;
        }

        void OnCanvasMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            dragRect = Rectangle.FromLTRB(Math.Min(dragStart.X, e.X), Math.Min(dragStart.Y, e.Y), Math.Max(dragStart.X, e.X), Math.Max(dragStart.Y, e.Y));
            canvas.Invalidate();
        }

        void OnCanvasUp(object sender, MouseEventArgs e)
        {
            if (!dragging || e.Button != MouseButtons.Left) return;
            dragging = false;
            Rectangle r = dragRect;
            dragRect = Rectangle.Empty;
            canvas.Invalidate();

            if (r.Width < 6 || r.Height < 6)
            {
                Zone hit = HitTest(e.Location);
                if (hit != null) EditZone(hit);
                return;
            }

            Point a = ToShot(r.Location), b = ToShot(new Point(r.Right, r.Bottom));
            Rectangle sr = Rectangle.Intersect(Rectangle.FromLTRB(a.X, a.Y, b.X, b.Y), new Rectangle(Point.Empty, ShotSize));
            if (sr.Width < 6 || sr.Height < 6) return;
            NewZone(sr);
        }

        void NewZone(Rectangle sr)
        {
            Zone z = new Zone();
            z.X = sr.X; z.Y = sr.Y; z.W = sr.Width; z.H = sr.Height;
            z.RefW = shot.Width; z.RefH = shot.Height;
            z.AnchorRight = sr.X + sr.Width / 2 > shot.Width / 2;
            z.AnchorBottom = sr.Y + sr.Height / 2 > shot.Height / 2;

            z.Name = "";
            z.Seconds = 600;
            string note;
            Rectangle slot = SnapToSlot(sr);
            try { Cursor = Cursors.WaitCursor; note = Describe(z, slot); }
            finally { Cursor = Cursors.Default; }
            if (slot != sr)
            {
                // use the exact slot Tibia drew
                sr = slot;
                z.X = sr.X; z.Y = sr.Y; z.W = sr.Width; z.H = sr.Height;
            }

            using (Bitmap crop = shot.Clone(sr, PixelFormat.Format32bppArgb))
            using (ZoneDialog d = new ZoneDialog(z, crop, true, note))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                z.Icon = IconStore.Remember(z.Name, z.Seconds, crop, z.Kind);
                Zones.Add(z);
            }
            canvas.Invalidate();
        }

        void EditZone(Zone z)
        {
            Rectangle sr = Rectangle.Intersect(z.RectIn(ShotSize), new Rectangle(Point.Empty, ShotSize));
            Bitmap crop = sr.Width > 1 && sr.Height > 1 ? shot.Clone(sr, PixelFormat.Format32bppArgb) : null;
            try
            {
                Zone copy = z.Clone();
                using (ZoneDialog d = new ZoneDialog(copy, crop, false, null))
                {
                    if (d.ShowDialog(this) != DialogResult.OK) return;
                    if (d.DeleteRequested) { Zones.Remove(z); canvas.Invalidate(); return; }
                    bool renamed = !string.Equals(copy.Name, z.Name, StringComparison.OrdinalIgnoreCase);
                    int i = Zones.IndexOf(z);
                    Zones[i] = copy;
                    if ((renamed || string.IsNullOrEmpty(copy.Icon)) && crop != null)
                        copy.Icon = IconStore.Remember(copy.Name, copy.Seconds, crop, copy.Kind);
                    else
                    {
                        LearnedIcon li = IconStore.Find(copy.Name);
                        if (li != null) { li.Seconds = copy.Seconds; li.Kind = copy.Kind; }
                    }
                }
            }
            finally { if (crop != null) crop.Dispose(); }
            canvas.Invalidate();
        }

        // read the F7 / SF7 / CF10 labels for the slots on this screenshot
        void ReadHotkeys(bool overwrite, bool userClicked)
        {
            List<string> changed = new List<string>();
            List<string> none = new List<string>();
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (Zone z in Zones)
                {
                    if (z.KeyOnly) continue;
                    if (!overwrite && z.Key != Keys.None) continue;
                    Rectangle r = z.RectIn(ShotSize);
                    if (!new Rectangle(Point.Empty, ShotSize).Contains(r)) continue;
                    Keys hk, hm; string label;
                    if (HotkeyReader.Read(ShotPix, r, out hk, out hm, out label))
                    {
                        if (z.Key != hk || z.Mods != hm) { z.Key = hk; z.Mods = hm; changed.Add(z.Name + "  [" + label + "]"); }
                    }
                    else none.Add(z.Name);
                }
            }
            finally { Cursor = Cursors.Default; }
            canvas.Invalidate();

            if (changed.Count > 0 || userClicked)
                MessageBox.Show(this,
                    (changed.Count > 0 ? "Hotkeys set from the screenshot:\n\n" + string.Join("\n", changed.ToArray()) : "No new hotkeys found.") +
                    (userClicked && none.Count > 0 ? "\n\nNo hotkey label on: " + string.Join(", ", none.ToArray()) +
                        "\n(those still start by clicking, or set a key yourself)" : ""),
                    "TibiaTimers", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // look for every item TibiaTimers already knows in this screenshot
        void AutoDetect(bool userClicked)
        {
            if (IconStore.All.Count == 0)
            {
                if (userClicked)
                    MessageBox.Show(this, "TibiaTimers doesn't know any items yet.\n\nMark a slot once and name it - after that it finds that item by itself on new screenshots.",
                        "TibiaTimers", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            List<string> added = new List<string>();
            Cursor = Cursors.WaitCursor;
            try
            {
                foreach (LearnedIcon li in IconStore.All)
                {
                    Pix t = li.Pix;
                    if (t == null) continue;
                    foreach (Rectangle hit in Matcher.FindAll(ShotPix, t))
                    {
                        bool overlaps = false;
                        foreach (Zone ez in Zones)
                            if (!ez.KeyOnly && ez.RectIn(ShotSize).IntersectsWith(hit)) { overlaps = true; break; }
                        if (overlaps) continue;

                        Zone z = new Zone();
                        z.Name = li.Name; z.Seconds = li.Seconds; z.Icon = li.File; z.Kind = li.Kind;
                        z.X = hit.X; z.Y = hit.Y; z.W = hit.Width; z.H = hit.Height;
                        z.RefW = shot.Width; z.RefH = shot.Height;
                        z.AnchorRight = hit.X + hit.Width / 2 > shot.Width / 2;
                        z.AnchorBottom = hit.Y + hit.Height / 2 > shot.Height / 2;
                        Keys hk, hm; string label;
                        if (HotkeyReader.Read(ShotPix, hit, out hk, out hm, out label)) { z.Key = hk; z.Mods = hm; }
                        Zones.Add(z);
                        added.Add(li.Name + (z.Key != Keys.None ? "  [" + z.KeyName + "]" : ""));
                    }
                }
            }
            finally { Cursor = Cursors.Default; }
            canvas.Invalidate();

            if (added.Count > 0)
                MessageBox.Show(this, "Found and added " + added.Count + " slot(s):\n\n" + string.Join("\n", added.ToArray()) +
                    "\n\nCheck them - right-click any wrong one to delete it.",
                    "TibiaTimers", MessageBoxButtons.OK, MessageBoxIcon.Information);
            else if (userClicked)
                MessageBox.Show(this, "No new known items found on this screenshot.", "TibiaTimers",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    // ======================================================================
    // Click-through outlines showing where TibiaTimers thinks your slots are.
    // A slot flashes green when a click / key on it is noticed.
    // ======================================================================
    class OutlineWindow : Form
    {
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000, WS_EX_TOPMOST = 0x8;
        const uint SWP_NOACTIVATE = 0x10, SWP_SHOWWINDOW = 0x40;

        public Func<List<Zone>> GetZones;
        public bool ShowAll = true;      // every slot (else only the highlighted ones)
        public Action Raised;            // it went to the top: put the cards / boxes back above it
        bool placedOnce;
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (!Visible) placedOnce = false; }
        public bool ShowNames = true;    // the slot's name under its frame
        public HashSet<string> Kept = new HashSet<string>();   // slots whose timer waits at 0:00 (red frame)
        public bool Blink;                                     // the red frames blink
        public bool Burst = true;                              // big fast flash when a timer runs out ...
        public int BurstEvery = 30;                            // ... and again every N seconds while it waits (0 = once)
        public const int BurstMs = 3000;
        readonly Dictionary<string, DateTime> keptSince = new Dictionary<string, DateTime>();
        readonly Dictionary<string, int> lastBurst = new Dictionary<string, int>();

        // 0 = calm, 1 / 2 = the two halves of the fast flash
        public int BurstState(Frame f)
        {
            if (!f.Kept || !Burst) return 0;
            DateTime since = DateTime.MaxValue;
            foreach (Zone z in f.Zones) { DateTime t; if (keptSince.TryGetValue(z.Id, out t) && t < since) since = t; }
            if (since == DateTime.MaxValue) return 0;
            double ms = (DateTime.UtcNow - since).TotalMilliseconds;
            bool on = ms < BurstMs || (BurstEvery > 0 && ms >= BurstEvery * 1000.0 && ms % (BurstEvery * 1000.0) < BurstMs);
            if (!on) return 0;
            return (DateTime.UtcNow.Millisecond / 150) % 2 == 0 ? 1 : 2;
        }

        void SyncKept()
        {
            foreach (string id in Kept) if (!keptSince.ContainsKey(id)) keptSince[id] = DateTime.UtcNow;
            List<string> gone = null;
            foreach (string id in keptSince.Keys) if (!Kept.Contains(id)) { if (gone == null) gone = new List<string>(); gone.Add(id); }
            if (gone != null) foreach (string id in gone) keptSince.Remove(id);
        }
        public static bool BlinkOn { get { return (DateTime.UtcNow.Millisecond / 500) == 0; } }
        readonly Dictionary<string, DateTime> flashes = new Dictionary<string, DateTime>();
        static readonly Color Key = Color.FromArgb(255, 0, 255);
        static readonly Font LabelFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        Rectangle lastBounds = Rectangle.Empty;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
                return cp;
            }
        }

        public OutlineWindow()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Key;
            TransparencyKey = Key; // everything magenta is see-through (and click-through)
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        // frames are worked out once (when slots / options / size change); a flash or a blink only redraws its own frame,
        // and the window itself only consists of the frame lines (Windows has far less to draw on top of Tibia)
        List<Frame> cached;
        bool lastBlink;

        public void Rebuild()
        {
            cached = Frames();
            Region rg = new Region(Rectangle.Empty);
            foreach (Frame f in cached)
            {
                Rectangle o = Area(f), i = Rectangle.Inflate(f.Rect, -5, -5);
                rg.Union(o);
                if (i.Width > 0 && i.Height > 0) rg.Exclude(i);
                if (ShowNames && !f.Kept) rg.Union(new Rectangle(f.Rect.X, f.Rect.Bottom, 200, 18));
            }
            Region old = Region;
            Region = rg;
            if (old != null) old.Dispose();
            Invalidate();
        }

        static Rectangle Area(Frame f) { return Rectangle.Inflate(f.Rect, f.Kept ? 9 : 3, f.Kept ? 9 : 3); }

        void InvalidateFrame(Frame f)
        {
            Rectangle a = Area(f);
            if (ShowNames && !f.Kept) a = Rectangle.Union(a, new Rectangle(f.Rect.X, f.Rect.Bottom, 200, 18));
            Invalidate(a);
        }

        public void Flash(string id)
        {
            flashes[id] = DateTime.UtcNow;
            if (cached == null) { Invalidate(); return; }
            foreach (Frame f in cached) if (f.Zones.Exists(z => z.Id == id)) InvalidateFrame(f);
        }

        // once per update: flashes that just ended and blinking frames get redrawn - nothing else
        public void TickEffects()
        {
            SyncKept();
            if (cached == null || !Visible) return;
            if (Burst && Kept.Count > 0)
                foreach (Frame f in cached)
                {
                    if (!f.Kept) continue;
                    int st = BurstState(f), was;
                    string k = f.Zones[0].Id;
                    if (!lastBurst.TryGetValue(k, out was) || was != st) { lastBurst[k] = st; InvalidateFrame(f); }
                }
            if (flashes.Count > 0)
            {
                List<string> ended = null;
                foreach (KeyValuePair<string, DateTime> kv in flashes)
                    if ((DateTime.UtcNow - kv.Value).TotalMilliseconds >= 700) { if (ended == null) ended = new List<string>(); ended.Add(kv.Key); }
                if (ended != null)
                    foreach (string id in ended)
                    {
                        flashes.Remove(id);
                        foreach (Frame f in cached) if (f.Zones.Exists(z => z.Id == id)) InvalidateFrame(f);
                    }
            }
            if (Blink && Kept.Count > 0 && BlinkOn != lastBlink)
            {
                lastBlink = BlinkOn;
                foreach (Frame f in cached) if (f.Kept) InvalidateFrame(f);
            }
        }

        public void Place(Rectangle client, bool visible)
        {
            if (!visible || client.IsEmpty)
            {
                if (Visible) Hide();
                return;
            }
            if (!Visible)
            {
                Bounds = client;
                Show();
            }
            if (client != lastBounds || !placedOnce)
            {
                // only when it moves / appears - and then the cards are put back above it (Raised)
                bool resized = client.Size != lastBounds.Size || !placedOnce;
                lastBounds = client;
                placedOnce = true;
                if (resized) { ClientSize = client.Size; Rebuild(); }
                SetWindowPos(Handle, HWND_TOPMOST, client.X, client.Y, client.Width, client.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);
                if (Raised != null) Raised();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Key);
            g.SmoothingMode = SmoothingMode.None;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SingleBitPerPixelGridFit; // no pink edges
            if (GetZones == null) return;
            if (cached == null) cached = Frames();
            foreach (Frame fr in cached)
            {
                int burst = BurstState(fr);
                if (burst == 0 && fr.Kept && Blink && !BlinkOn) continue;   // the "off" half of the blink
                bool flash = false;
                foreach (Zone z in fr.Zones)
                {
                    DateTime t;
                    if (flashes.TryGetValue(z.Id, out t) && (DateTime.UtcNow - t).TotalMilliseconds < 700) flash = true;
                }
                DrawZone(g, fr.Rect, fr.Zones[0], flash, fr.Kept, ShowNames, burst);
            }
        }

        // one frame per slot - slots of the same item right next to / under each other share one bigger frame
        public class Frame { public Rectangle Rect; public List<Zone> Zones = new List<Zone>(); public bool Kept; }

        public List<Frame> Frames()
        {
            List<Frame> l = new List<Frame>();
            if (GetZones == null) return l;
            foreach (Zone z in GetZones())
            {
                if (z.KeyOnly) continue;
                bool kept = Kept.Contains(z.Id);
                if (!kept && (!ShowAll || z.Disabled)) continue;
                Frame f = new Frame();
                f.Rect = z.RectIn(ClientSize); f.Kept = kept; f.Zones.Add(z);
                l.Add(f);
            }
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int i = 0; i < l.Count && !merged; i++)
                    for (int j = i + 1; j < l.Count && !merged; j++)
                    {
                        Frame a = l[i], b = l[j];
                        if (a.Kept != b.Kept || a.Zones[0].ItemKey != b.Zones[0].ItemKey) continue;
                        Rectangle near = Rectangle.Inflate(a.Rect, 8, 8);
                        if (!near.IntersectsWith(b.Rect)) continue;
                        a.Rect = Rectangle.Union(a.Rect, b.Rect);
                        a.Zones.AddRange(b.Zones);
                        l.RemoveAt(j);
                        merged = true;
                    }
            }
            return l;
        }

        public static void DrawZone(Graphics g, Rectangle r, Zone z, bool flash, bool kept, bool names)
        {
            DrawZone(g, r, z, flash, kept, names, 0);
        }

        // burst: a thick double frame that switches yellow / red fast - meant to catch the eye from the side
        public static void DrawZone(Graphics g, Rectangle r, Zone z, bool flash, bool kept, bool names, int burst)
        {
            if (burst > 0)
            {
                Color a = burst == 1 ? Color.FromArgb(255, 225, 0) : Color.FromArgb(255, 40, 30);
                Color b = burst == 1 ? Color.FromArgb(255, 40, 30) : Color.White;
                Rectangle o = Rectangle.Inflate(r, 6, 6);
                using (Pen p = new Pen(a, 5f)) g.DrawRectangle(p, o.X + 2, o.Y + 2, o.Width - 5, o.Height - 5);
                using (Pen p = new Pen(b, 3f)) g.DrawRectangle(p, r.X + 1, r.Y + 1, r.Width - 3, r.Height - 3);
                return;
            }
            Color c = flash ? Color.Lime : kept ? Color.FromArgb(235, 60, 50) : (z.IsSpell ? Color.FromArgb(120, 190, 255) : Color.FromArgb(232, 178, 54));
            if (flash) using (SolidBrush b = new SolidBrush(Color.FromArgb(0, 200, 0))) g.FillRectangle(b, r.X, r.Y, r.Width, 4);
            using (Pen p = new Pen(c, kept ? 3f : 2f)) g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            if (names && !kept) using (SolidBrush tb = new SolidBrush(c)) g.DrawString(z.Name, LabelFont, tb, r.X, r.Bottom + 1);   // the red "waiting" frame never gets a name
        }

        // what decides the frames (not the blink - that only redraws the red frames)
        public int Look
        {
            get
            {
                int h = (ShowAll ? 1 : 0) + (ShowNames ? 2 : 0) + (Blink ? 4 : 0);
                foreach (string k in Kept) h = h * 31 + k.GetHashCode();
                if (GetZones != null)
                    foreach (Zone z in GetZones())
                        h = h * 31 + z.Id.GetHashCode() + z.X * 7 + z.Y * 13 + z.W * 17 + z.H * 19 + z.RefW + z.RefH * 3 + (z.Disabled ? 5 : 0) + (z.KeyOnly ? 11 : 0) + (z.AnchorRight ? 23 : 0) + (z.AnchorBottom ? 29 : 0) + (z.Name ?? "").GetHashCode();
                return h;
            }
        }
    }

    // ======================================================================
    // Small "type a name" window
    // ======================================================================
    class InputForm : Form
    {
        readonly TextBox box;

        public static string Ask(string title, string text, string value)
        {
            return Ask(title, text, value, null);
        }

        // like Ask, but null when cancelled (so an empty answer can mean something)
        public static string AskOrNull(string title, string text, string value)
        {
            using (InputForm f = new InputForm(title, text, value))
                return f.ShowDialog() == DialogResult.OK ? f.box.Text : null;
        }

        public static string Ask(string title, string text, string value, string[] suggestions)
        {
            using (InputForm f = new InputForm(title, text, value))
            {
                if (suggestions != null)
                {
                    f.box.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                    f.box.AutoCompleteSource = AutoCompleteSource.CustomSource;
                    f.box.AutoCompleteCustomSource.AddRange(suggestions);
                }
                return f.ShowDialog() == DialogResult.OK ? f.box.Text : "";
            }
        }

        InputForm(string title, string text, string value)
        {
            Text = "TibiaTimers - " + title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 9.5f);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 1;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.Padding = new Padding(14);

            Label l = new Label();
            l.AutoSize = true;
            l.MaximumSize = new Size(360, 0);
            l.Text = text;
            l.Margin = new Padding(3, 3, 3, 8);
            t.Controls.Add(l);

            box = new TextBox();
            box.Width = 340;
            box.Text = value ?? "";
            box.Margin = new Padding(3, 3, 3, 12);
            t.Controls.Add(box);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            Button cancel = new Button(); cancel.Text = "Cancel"; cancel.AutoSize = true; cancel.MinimumSize = new Size(90, 30);
            cancel.DialogResult = DialogResult.Cancel;
            Button ok = new Button(); ok.Text = "OK"; ok.AutoSize = true; ok.MinimumSize = new Size(90, 30);
            ok.DialogResult = DialogResult.OK;
            buttons.Controls.Add(cancel);
            buttons.Controls.Add(ok);
            t.Controls.Add(buttons);

            Controls.Add(t);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    // ======================================================================
    // Tray app
    // ======================================================================
    partial class App : ApplicationContext
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
        bool rmouseWas, pasteKeyWas, picsToggleWas; LabelSlot rightOn;
        const int VK_LBUTTON = 0x01, VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12;
        const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string AppName = "TibiaTimers";
        static readonly string[] ImageExts = { ".png", ".jpg", ".jpeg", ".bmp" };

        NotifyIcon tray;
        Control invoker;
        Settings settings;
        System.Windows.Forms.Timer tick;
        ToolStripMenuItem enabledItem, moveItem, soundItem, alwaysItem, autostartItem, itemsItem, spellsItem, outlineItem, minMenu;
        OutlineWindow outlines;
        DateTime outlinesUntil = DateTime.MinValue; // show outlines for a moment after setup

        // one running timer per item name; it can have several boxes (next to the slot + copies)
        class Group
        {
            public string Key;
            public Zone Zone;                  // slot it was started from (box sits there)
            public TimerState State = new TimerState();
            public TimerWindow Main;
            public List<TimerWindow> Copies = new List<TimerWindow>();

            public List<TimerWindow> Windows
            {
                get
                {
                    List<TimerWindow> l = new List<TimerWindow>();
                    if (Main != null && !Main.IsDisposed) l.Add(Main);
                    foreach (TimerWindow c in Copies) if (!c.IsDisposed) l.Add(c);
                    return l;
                }
            }

            public void CloseAll()
            {
                foreach (TimerWindow w in Windows) w.Close();
                Main = null;
                Copies.Clear();
            }
        }

        readonly Dictionary<string, Group> running = new Dictionary<string, Group>();
        readonly List<TimerWindow> previews = new List<TimerWindow>();
        readonly Dictionary<string, bool> keyWas = new Dictionary<string, bool>();
        bool mouseWas, hideWas;
        string lastCharacter;
        string playingChar;   // the character in Tibia's title, always kept up to date
        ToolStripMenuItem hideItem, hideKeyItem, volumeMenu;
        public static int CurrentVolume = 80;
        ToolStripMenuItem profileMenu;
        bool moveMode;
        bool setupOpen;
        IntPtr tibiaHwnd = IntPtr.Zero;

        bool updating;
        System.Windows.Forms.Timer updateTimer;

        public App(bool afterUpdate, Version updatedFrom)
        {
            settings = Settings.Load();
            ApplyLookSettings();
            IconStore.Load();

            invoker = new Control();
            CooldownTracker.OwnTime = n => Secs(n, 0);
            IntPtr forceHandle = invoker.Handle;

            tray = new NotifyIcon();
            tray.Icon = MakeIcon();
            tray.Text = "TibiaTimers";
            tray.ContextMenuStrip = BuildMenu();
            tray.Visible = true;
            tray.DoubleClick += (s, e) => OpenMain(null);

            if (IsAutostartOn()) SetAutostart(true);

            RestoreRunning();   // timers that were running before an update / restart carry on
            RestoreQuick();     // quick timers, raids, stopwatches and spawn cards too

            Perf.StartWatchdog();
            try
            {
                snapLink = new SnapLink(); snapLink.Render = SnapFrame;
                snapLink.TaskbarBack = () => { try { tray.Visible = false; tray.Visible = true; Perf.Note("taskbar restarted - tray icon put back"); } catch { } };
            }
            catch { }
            Wiki.UseProxy = settings.WikiProxy;
            Perf.Note("TibiaTimers v" + Updater.CurrentText + " started");
            tick = new System.Windows.Forms.Timer();
            tick.Interval = 15;
            tick.Tick += OnTick;
            tick.Start();

            updateTimer = new System.Windows.Forms.Timer();
            updateTimer.Interval = 15000;
            updateTimer.Tick += (s, e) => { updateTimer.Interval = 60 * 60 * 1000; CheckForUpdates(false); };
            updateTimer.Start();

            ApplyObsSettings();
            FetchWikiPictures(false); // fills in pictures for timers you already have
            if (!settings.CopiesFixed) invoker.BeginInvoke((Action)FixCopiedProfiles);
            if (afterUpdate)
            {
                string notes = ChangeLog.TextSince(updatedFrom);
                if (notes.Length > 0)
                {
                    // shown once Tibia isn't the active window (never pops up while you play)
                    System.Windows.Forms.Timer wn = new System.Windows.Forms.Timer();
                    wn.Interval = 3000;
                    wn.Tick += (s2, e2) =>
                    {
                        if (TibiaWindow.IsTibia(TibiaWindow.Foreground)) return;
                        wn.Stop(); wn.Dispose();
                        new WhatsNewForm("TibiaTimers updated to v" + Updater.CurrentText + "!", notes).Show();
                    };
                    wn.Start();
                }
            }
            else if (settings.Zones.Count == 0)
            {
                OpenMain("timers");
                Toast.Popup("TibiaTimers is running.\nDouble-click the hourglass in the tray to open it anytime.", false);
            }
            else
                Toast.Popup("TibiaTimers is running (" + settings.Zones.Count + " timer" + (settings.Zones.Count == 1 ? "" : "s") + ").", false);
        }

        ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem open = new ToolStripMenuItem("Open TibiaTimers", null, (s, e) => OpenMain(null));
            open.Font = new Font(open.Font, FontStyle.Bold);
            menu.Items.Add(open);
            menu.Items.Add("Set up slots (latest screenshot)", null, (s, e) => OpenSetup());
            menu.Items.Add("Quick timer / raid message...", null, (s, e) => OpenQuick());
            menu.Items.Add("Bookings of a spawn...", null, (s, e) => OpenSpawnSearch());
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem alwaysItem = new ToolStripMenuItem("Show while Tibia isn't the active window");
            alwaysItem.Click += (s, e) => { settings.AlwaysShow = !settings.AlwaysShow; settings.Save(); RefreshMain(); };
            menu.Opening += (s, e) => { alwaysItem.Checked = settings.AlwaysShow; };
            menu.Items.Add(alwaysItem);
            hideItem = new ToolStripMenuItem("Hide all timers");
            hideItem.Checked = settings.HideAll;
            hideItem.Click += (s, e) => SetHideAll(!settings.HideAll);
            menu.Items.Add(hideItem);
            menu.Items.Add("Stop all running timers", null, (s, e) => StopAll());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Update button pictures now (newest screenshot)", null, (s, e) => ReadNewestNow());
            ToolStripMenuItem autoPics = new ToolStripMenuItem("Update button pictures with every new screenshot");
            autoPics.Click += (s, e) => { settings.AutoLabels = !settings.AutoLabels; settings.Save(); RefreshMain(); };
            menu.Opening += (s, e) => { autoPics.Checked = settings.AutoLabels; };
            menu.Items.Add(autoPics);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Check for updates", null, (s, e) => CheckForUpdates(true));
            menu.Items.Add("Exit", null, (s, e) => ExitApp());
            return menu;
        }

        // ================= main loop =================

        static bool IsDown(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }

        static bool ModsMatch(Keys m)
        {
            return IsDown(VK_CONTROL) == ((m & Keys.Control) != 0)
                && IsDown(VK_SHIFT) == ((m & Keys.Shift) != 0)
                && IsDown(VK_MENU) == ((m & Keys.Alt) != 0);
        }

        void OnTick(object sender, EventArgs e)
        {
            tickWatch.Restart();
            try { OnTick2(); KeepOwnWindowOnTop(); }
            finally
            {
                tickWatch.Stop();
                Perf.Tick(tickWatch.Elapsed.TotalMilliseconds);
            }
        }

        readonly System.Diagnostics.Stopwatch tickWatch = new System.Diagnostics.Stopwatch();

        void OnTick2()
        {
            IntPtr fg = TibiaWindow.Foreground;
            bool tibiaFg = TibiaWindow.IsTibia(fg);
            if (tibiaFg) tibiaHwnd = fg;
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty && !tibiaFg) tibiaHwnd = IntPtr.Zero;

            bool armed = settings.Enabled && tibiaFg && !moveMode && !setupOpen && !client.IsEmpty;

            // --- right click on a button picture (city, element ...): TibiaTimers' small menu (only watched, nothing sent to Tibia) ---
            bool rmouse = IsDown(0x02);
            if (rmouse && !rmouseWas && tibiaFg && !client.IsEmpty && settings.LabelRightClick && !setupOpen)
            {
                Point p = Cursor.Position;
                Point cp = new Point(p.X - client.X, p.Y - client.Y);
                rightOn = null;
                foreach (LabelSlot ls in Pictures.Slots)
                    if (ls.On && ls.RefW > 0 && ls.Name.Length > 0 && ls.RectIn(client.Size).Contains(cp)) { rightOn = ls; break; }
            }
            if (!rmouse && rmouseWas && rightOn != null)
            {
                LabelSlot ls = rightOn; rightOn = null;
                System.Windows.Forms.Timer rt = new System.Windows.Forms.Timer(); rt.Interval = 120;
                rt.Tick += (s2, e2) => { rt.Stop(); rt.Dispose(); ButtonMenu(ls); };
                rt.Start();
            }
            rmouseWas = rmouse;

            // --- mouse click on a slot ---
            bool mouse = IsDown(VK_LBUTTON);
            if (armed && mouse && !mouseWas)
            {
                Point p = Cursor.Position;
                if (client.Contains(p))
                {
                    Point cp = new Point(p.X - client.X, p.Y - client.Y);
                    LogClick(cp, client.Size);
                    foreach (Zone z in settings.Zones)
                        if (z.OnClick && z.RectIn(client.Size).Contains(cp))
                        {
                            FlashOutline(z);
                            lastInput = "click on " + z.Name + (z.Disabled ? " (switched off - only trackers)" : Wanted(z) ? "" : " (hidden by filter)");
                            Trigger(z); // a switched-off / filtered slot shows no box, but still feeds trackers and multi-action cooldowns
                        }
                }
            }
            mouseWas = mouse;

            // --- keys ---
            foreach (Zone z in settings.Zones)
            {
                if (z.Key == Keys.None) continue;
                bool down = IsDown((int)z.Key);
                bool was;
                keyWas.TryGetValue(z.Id, out was);
                if (down && !was && ModsMatch(z.Mods))
                {
                    if (armed)
                    {
                        FlashOutline(z);
                        lastInput = z.KeyName + " \u2192 " + z.Name + (z.Disabled ? " (switched off - only trackers)" : Wanted(z) ? "" : " (hidden by filter)");
                        Trigger(z);
                    }
                    else if (!tibiaFg) lastInput = z.KeyName + " ignored - Tibia wasn't the active window";
                    else if (!settings.Enabled) lastInput = z.KeyName + " ignored - timers are off";
                }
                keyWas[z.Id] = down;
            }

            // --- timer boxes ---
            // hide-all hotkey
            if (settings.HideKey != Keys.None)
            {
                bool hd = IsDown((int)settings.HideKey);
                if (tibiaFg && hd && !hideWas && ModsMatch(settings.HideMods)) SetHideAll(!settings.HideAll);
                hideWas = hd;
            }

            bool show = !client.IsEmpty && (tibiaFg || menuOpen || (settings.AlwaysShow && !TibiaCovered(client)) || moveMode) && (!settings.HideAll || moveMode);
            // not logged in (Tibia's title is just "Tibia", without " - character"): nothing on top of Tibia
            // (the LIVE / REC badge stays - it's about OBS, not the game)
            lastShow = show; lastTibiaFg = tibiaFg;
            bool badgeShow = show;
            if (show && !moveMode && !setupOpen && TibiaWindow.Character(tibiaHwnd) == null) show = false;

            // hold Ctrl (move) or Alt (resize) while in Tibia -> timers can be grabbed
            bool grab = moveMode || (tibiaFg && (IsDown(VK_CONTROL) || IsDown(VK_MENU)));
            foreach (TimerWindow tw in AllWindows())
                if (!tw.IsDisposed && !tw.Busy && tw.ClickThrough == grab) tw.SetClickThrough(!grab);
            Perf.Mark("input");
            UpdateBadge(client, badgeShow, grab);
            Perf.Mark("badge");
            UpdateBookings(client, show, grab);
            Perf.Mark("bookings");
            UpdateMusic(client, show, grab);
            Perf.Mark("music");
            // hotkeys (changeable on the Hotkeys page)
            bool qk = settings.QuickOn && Hotkey.Pressed(settings.QuickKeys);          // anywhere (e.g. right after copying a raid message in Discord)
            if (qk && !quickKeyWas) OpenQuick();
            quickKeyWas = qk;
            bool sk = Hotkey.Pressed(settings.SpawnKeys);
            if (sk && !spawnKeyWas) OpenSpawnSearch();
            spawnKeyWas = sk;
            bool tk = tibiaFg && Hotkey.Pressed(settings.SpawnToggleKeys);            // only in Tibia
            if (tk && !spawnToggleWas) { settings.SpawnHidden = !settings.SpawnHidden; settings.Save(); }
            spawnToggleWas = tk;
            bool ok2 = tibiaFg && Hotkey.Pressed(settings.OwnToggleKeys);
            if (ok2 && !ownToggleWas) { settings.BookHidden = !settings.BookHidden; settings.Save(); }
            ownToggleWas = ok2;
            bool mk = tibiaFg && Hotkey.Pressed(settings.MarkKeys);
            if (mk && !markKeyWas) DrawMark();
            markKeyWas = mk;
            bool vk = tibiaFg && Hotkey.Pressed(settings.PicsToggleKeys);
            if (vk && !picsToggleWas) { settings.OwnPicsHidden = !settings.OwnPicsHidden; settings.Save(); picsDirty = true; }
            picsToggleWas = vk;
            bool pk = tibiaFg && Hotkey.Pressed(settings.PasteKeys);
            if (pk && !pasteKeyWas) PasteOnTibia();
            pasteKeyWas = pk;
            UpdateQuick(client, show, grab);
            UpdatePictures(client, show, grab);
            UpdateMarks(client, show, grab);
            Perf.Mark("pictures");
            SaveRunning(false);
            SaveQuick(false);

            if (tibiaFg) { string pc = TibiaWindow.Character(fg); if (pc != null || playingChar == null) playingChar = pc; }
            if (tibiaFg && playingChar != null && settings.AutoProfile) CheckRename(playingChar);   // also when you were logged in already (once per 12 h)

            // switch to the profile named like the character you're playing
            if (tibiaFg && settings.AutoProfile && !setupOpen && !moveMode)
            {
                string ch = TibiaWindow.Character(fg);
                if (ch != lastCharacter)
                {
                    lastCharacter = ch;
                    if (ch != null) CheckRename(ch);
                    if (ch != null)
                    {
                        string pn = settings.ProfileForChar(ch);
                        if (pn == null)
                        {
                            // first time on this character: its own fresh, empty profile to set up
                            pn = Settings.CleanName(ch);
                            if (settings.ProfileNames.Contains(pn)) pn = pn + " (char)";
                            settings.ProfileZones(pn);
                            settings.CharProfile[ch.ToLowerInvariant()] = pn;
                            settings.Save();
                            SwitchProfile(pn, false);
                            Toast.Popup("New character " + ch + ": fresh empty profile.\nSet up its slots in TibiaTimers > Timers > Set up slots.\n(Want another profile for it? Profiles > Use.)", false);
                        }
                        else if (pn != settings.Active) SwitchProfile(pn, false);
                    }
                }
            }

            // slot outlines (all slots, and/or a red frame on slots whose timer waits at 0:00)
            bool justSetUp = DateTime.UtcNow < outlinesUntil;
            HashSet<string> kept = settings.OutlineKept && !justSetUp ? KeptSlots() : new HashSet<string>();
            bool outlinesOn = (settings.ShowOutlines || justSetUp || kept.Count > 0) && !setupOpen && settings.Zones.Count > 0;
            if (outlinesOn && outlines == null)
            {
                outlines = new OutlineWindow();
                outlines.GetZones = () => settings.Zones;
                outlines.Raised = RaiseAboveOutlines;   // switched-off slots only get the red "waiting at 0:00" frame
            }
            if (outlines != null)
            {
                outlines.ShowAll = settings.ShowOutlines || justSetUp;
                outlines.ShowNames = settings.OutlineNames || justSetUp;
                outlines.Kept = kept;
                outlines.Blink = settings.OutlineBlink;
                outlines.Burst = settings.OutlineBurst;
                outlines.BurstEvery = settings.OutlineBurstEvery;
                int look = outlines.Look;
                if (look != outlinesLook) { outlinesLook = look; if (outlines.Visible) outlines.Rebuild(); }
                outlines.Place(client, outlinesOn && show);
                outlines.TickEffects();
            }
            List<string> finished = null;
            DateTime now = DateTime.UtcNow;
            foreach (Group g in running.Values)
            {
                if (!g.State.Done && !g.State.Paused)
                {
                    int left = g.State.Remaining;
                    bool seen = g.Windows.Count > 0 && !IsMuted(g.Key); // no sound: muted, or nothing on screen (switched-off slot, no tracker)
                    if (!g.State.Warned && g.Zone.WarnSec > 0 && left <= g.Zone.WarnSec && left > 0)
                    {
                        g.State.Warned = true;
                        if (settings.Sound && seen) Sounds.Play(g.Zone.WarnSound, settings.Volume);
                    }
                    if (now >= g.State.EndUtc)
                    {
                        g.State.Done = true;
                        g.State.DoneUtc = now;
                        if (settings.Sound && seen) Sounds.Play(g.Zone.Sound, settings.Volume);
                    }
                }
                bool keep = KeepAtZero(g.Key);
                if (g.State.Done && !keep && !moveMode && (now - g.State.DoneUtc).TotalSeconds > 6)
                {
                    g.CloseAll();
                    (finished = finished ?? new List<string>()).Add(g.Key);
                    continue;
                }
            }
            if (finished != null) foreach (string k in finished) running.Remove(k);

            Perf.Mark("outlines+sounds");
            // docked columns first (only the visible members, no gaps), then everything else
            UpdateIdle();
            List<TimerWindow> wins = AllWindows();
            HashSet<TimerWindow> placed = new HashSet<TimerWindow>();
            if (!client.IsEmpty)
                foreach (Dock d in settings.Docks)
                {
                    // everyone in the column: same height, and the width of the widest one (e.g. "1:00:00")
                    List<TimerWindow> col = new List<TimerWindow>();
                    foreach (string key in d.Members)
                        foreach (TimerWindow c in wins) if (c.Key == key) { col.Add(c); break; }
                    int maxW = 0;
                    foreach (TimerWindow w in col)
                    {
                        if (!w.Busy && w.Height != d.H) w.ApplyHeight(d.H);
                        maxW = Math.Max(maxW, TimerWindow.Measure(w.Height, w.Zone).Width);
                    }
                    int cy = d.Y;
                    foreach (TimerWindow w in col)
                    {
                        placed.Add(w);
                        w.Tick();
                        if (w.Width != maxW) { w.Width = maxW; w.Invalidate(); }
                        w.Place(new Point(client.X + d.X, client.Y + cy), w.Preview || show);
                        cy += w.Height + 2;
                    }
                }
            // multi actions: the running ones of one slot sit in a tidy column, in Tibia's order, no gaps
            Dictionary<Zone, List<TimerWindow>> cols = new Dictionary<Zone, List<TimerWindow>>();
            foreach (TimerWindow w in wins)
            {
                if (placed.Contains(w) || w.Extra != null || w.Zone.Parent == null) continue;
                List<TimerWindow> l;
                if (!cols.TryGetValue(w.Zone.Parent, out l)) cols[w.Zone.Parent] = l = new List<TimerWindow>();
                l.Add(w);
            }
            foreach (List<TimerWindow> l in cols.Values)
            {
                l.Sort((a, b) => a.Zone.StackIndex.CompareTo(b.Zone.StackIndex));
                int h = 0;
                foreach (TimerWindow w in l) h = Math.Max(h, w.Busy ? 0 : w.Height);
                foreach (TimerWindow w in l) if (w.Busy) h = w.Height; // the one being resized leads
                for (int i = 0; i < l.Count; i++)
                {
                    l[i].Zone.ShownIndex = i;
                    if (!l[i].Busy && l[i].Height != h) l[i].ApplyHeight(h); // same size in the column
                }
                int mw = 0;
                foreach (TimerWindow w in l) mw = Math.Max(mw, TimerWindow.Measure(w.Height, w.Zone).Width);
                foreach (TimerWindow w in l) if (w.Width != mw) { w.Width = mw; w.Invalidate(); }
            }
            foreach (TimerWindow w in wins)
                if (!placed.Contains(w)) PlaceBox(w, client, w.Preview || show);
        }

        // ================= docking =================

        Dock DockOf(TimerWindow w)
        {
            foreach (Dock d in settings.Docks) if (d.Members.Contains(w.Key)) return d;
            return null;
        }

        Dock draggingDock;
        int draggingOffset;

        void OnDragStarted(TimerWindow w)
        {
            draggingDock = null;
            Dock d = DockOf(w);
            if (d == null) return;
            if (IsDown(VK_SHIFT)) { Undock(w, false); return; } // Ctrl+Shift+drag = pull this one out
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            draggingDock = d;
            draggingOffset = client.IsEmpty ? 0 : w.Top - (client.Y + d.Y);
        }

        void OnMoved(TimerWindow w)
        {
            if (draggingDock == null) return;
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty) return;
            draggingDock.X = w.Left - client.X;
            draggingDock.Y = w.Top - client.Y - draggingOffset; // the rest of the column follows
        }

        void Undock(TimerWindow w, bool save)
        {
            Dock d = DockOf(w);
            if (d == null) return;
            d.Members.Remove(w.Key);
            if (d.Members.Count < 2) settings.Docks.Remove(d);
            if (save) { StorePosition(w); settings.Save(); }
        }

        // dropped near another timer? snap into its column
        bool TrySnap(TimerWindow w, Rectangle client)
        {
            TimerWindow best = null;
            bool below = true;
            int bestGap = 20;
            foreach (TimerWindow o in AllWindows())
            {
                if (o == w || !o.Visible || o.IsDisposed) continue;
                if (Math.Abs(o.Left - w.Left) > 30) continue;
                int gb = Math.Abs(w.Top - o.Bottom), ga = Math.Abs(o.Top - w.Bottom);
                if (gb < bestGap) { bestGap = gb; best = o; below = true; }
                if (ga < bestGap) { bestGap = ga; best = o; below = false; }
            }
            if (best == null) return false;
            Dock d = DockOf(best);
            if (d == null)
            {
                d = new Dock();
                d.X = best.Left - client.X; d.Y = best.Top - client.Y; d.H = best.Height;
                d.Members.Add(best.Key);
                settings.Docks.Add(d);
            }
            int i = d.Members.IndexOf(best.Key);
            if (below) d.Members.Insert(i + 1, w.Key);
            else
            {
                d.Members.Insert(i, w.Key);
                if (i == 0) d.Y -= d.H + 2; // keep the old top where it was
            }
            w.ApplyHeight(d.H);
            settings.Save();
            return true;
        }

        void PlaceBox(TimerWindow w, Rectangle client, bool show)
        {
            w.Tick();
            if (client.IsEmpty) { w.Place(Point.Empty, false); return; }
            Point p = w.Extra != null
                ? new Point(client.X + w.Extra.X, client.Y + w.Extra.Y)
                : TimerPos(w.Zone, client, w.Size);
            w.Place(p, show);
        }

        List<TimerWindow> AllWindows()
        {
            List<TimerWindow> l = new List<TimerWindow>();
            foreach (Group g in running.Values) l.AddRange(g.Windows);
            foreach (TimerWindow pv in previews) if (!pv.IsDisposed) l.Add(pv);
            foreach (TimerWindow iw in idle.Values) if (!iw.IsDisposed) l.Add(iw);
            return l;
        }

        // ---- trackers: boxes that are always on screen, 0:00 = ready ----
        readonly Dictionary<Extra, TimerWindow> idle = new Dictionary<Extra, TimerWindow>();
        static readonly TimerState readyState = MakeReady();

        static TimerState MakeReady()
        {
            TimerState t = new TimerState();
            t.Done = true;
            t.DoneUtc = DateTime.UtcNow.AddDays(-1);
            return t;
        }

        void CloseIdle(Extra ex)
        {
            TimerWindow w;
            if (idle.TryGetValue(ex, out w)) { if (!w.IsDisposed) w.Close(); idle.Remove(ex); }
        }

        Zone TrackZone(Extra ex)
        {
            Zone z = new Zone();
            z.Id = "track:" + ex.Id;
            DbEntry e = GameDb.Find(ex.Name);
            Zone known = KnownZone(ex.Name); // one of your slots / multi actions with that name
            z.Name = e != null ? e.Name : known != null ? known.Name : ex.Name.Trim();
            z.Seconds = e != null ? e.Shown : known != null ? known.Seconds : 0; // (your own time is applied when it starts)
            if (e != null ? e.IsSpell : known != null && known.IsSpell) z.Kind = "spell";
            if (known != null) z.Icon = known.Icon; // its picture from your screenshot if TibiaWiki has none built in
            z.KeyOnly = true; z.OnClick = false;
            return z;
        }

        // a slot (or a multi action) of yours with this name - for things that aren't in the built-in list
        public Zone KnownZone(string name)
        {
            string k = Extra.Canon(name);
            foreach (Zone z in settings.Zones)
                if (!z.Multi && Extra.Canon(z.Name) == k) return z;
            foreach (Zone z in settings.Zones)
                if (z.Multi)
                    foreach (Zone.MultiAction a in z.ActionList)
                        if (Extra.Canon(a.Name) == k)
                        {
                            Zone t = new Zone();
                            t.Name = a.Name; t.Seconds = a.Seconds; t.Kind = a.IsSpell ? "spell" : "item";
                            LearnedIcon li = IconStore.Find(a.Name);
                            if (li != null) t.Icon = li.File;
                            return t;
                        }
            return null;
        }

        // normal cooldown: built-in list, else your slot's time
        public int KnownTime(string name)
        {
            DbEntry e = GameDb.Find(name);
            if (e != null) return e.Shown;
            Zone z = KnownZone(name);
            return z != null ? z.Seconds : 0;
        }

        // names to suggest for trackers: everything built in + everything on your slots
        public string[] TrackSuggestions()
        {
            List<string> l = new List<string>(GameDb.Suggestions());
            foreach (Zone z in settings.Zones)
            {
                if (!z.Multi && z.Name.Trim().Length > 0 && !l.Contains(z.Name.Trim())) l.Add(z.Name.Trim());
                if (z.Multi) foreach (Zone.MultiAction a in z.ActionList) if (a.Name.Trim().Length > 0 && !l.Contains(a.Name.Trim())) l.Add(a.Name.Trim());
            }
            foreach (LearnedIcon li in IconStore.All) if (li.Name.Trim().Length > 0 && !l.Contains(li.Name.Trim())) l.Add(li.Name.Trim()); // everything it ever recognized
            return l.ToArray();
        }

        bool RunningFor(Extra ex)
        {
            string k = Extra.Canon(ex.Name);
            foreach (Group g in running.Values) if (Extra.Canon(g.Key) == k) return true;
            return false;
        }

        // called every tick: trackers that aren't counting down show their "ready" box
        void UpdateIdle()
        {
            List<Extra> gone = new List<Extra>();
            foreach (Extra ex in idle.Keys)
                if (!ex.Always || ex.Off || !settings.Extras.Contains(ex) || RunningFor(ex) || moveMode || idle[ex].IsDisposed) gone.Add(ex);
            foreach (Extra ex in gone) CloseIdle(ex);
            if (moveMode) return;
            foreach (Extra ex in settings.Extras)
                if (ex.Always && !ex.Off && !idle.ContainsKey(ex) && !RunningFor(ex))
                    idle[ex] = NewBox(TrackZone(ex), readyState, ex, false);
        }

        public void AddTracker(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0) return;
            DbEntry e = GameDb.Find(name);
            Zone known = e == null ? KnownZone(name) : null;
            if (known != null) name = known.Name;
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            Size cs = client.IsEmpty ? new Size(1280, 720) : client.Size;
            int n = 0;
            foreach (Extra o in settings.Extras) if (o.Track) n++;
            Extra ex = new Extra();
            ex.Name = e != null ? e.Name : name;
            ex.Track = true; ex.Always = true;
            ex.X = cs.Width / 2 + 80; ex.Y = 60 + (n % 12) * 44;
            settings.Extras.Add(ex);
            settings.Save();
            int t0 = KnownTime(ex.Name);
            Toast.Popup("Tracking " + ex.Name + (t0 > 0 ? " (" + Zone.TimeText(Secs(ex.Name, t0)) + ")" : " - set its time with the clock button") +
                ".\nIt starts when you use it with a slot, hotkey or multi action set up in TibiaTimers.\nHold Ctrl and drag the box where you want it.", false);
        }

        // your own cooldown time for a spell / item (e.g. with an upgrade), else the normal one
        public int Secs(string name, int normal)
        {
            int v;
            return settings.CdOverride.TryGetValue(Extra.Canon(name), out v) && v > 0 ? v : normal;
        }

        public bool HasOwnTime(string name)
        {
            return settings.CdOverride.ContainsKey(Extra.Canon(name));
        }

        // "30", "0:30", "1:05", "90s", "2m" -> seconds; 0 = invalid / empty
        public static int ParseTime(string t)
        {
            t = (t ?? "").Trim().ToLowerInvariant().Replace(" ", "");
            if (t.Length == 0) return 0;
            int a, b;
            string[] p = t.Split(':');
            if (p.Length == 2 && int.TryParse(p[0], out a) && int.TryParse(p[1], out b)) return a * 60 + b;
            if (t.EndsWith("m") && int.TryParse(t.TrimEnd('m'), out a)) return a * 60;
            if (t.EndsWith("s") && int.TryParse(t.TrimEnd('s'), out a)) return a;
            if (int.TryParse(t, out a)) return a;
            return 0;
        }

        // asks for your own cooldown time; empty = back to normal
        public void AskOwnTime(string name, int normal, IWin32Window owner)
        {
            string key = Extra.Canon(name);
            DbEntry e = GameDb.Find(name);
            string shown = e != null ? e.Name : name;
            int cur = Secs(name, normal);
            string ans = InputForm.AskOrNull("Cooldown time - " + shown,
                "Your cooldown for " + shown + " (e.g. with an upgrade or equipment).\n" +
                "Normal: " + Zone.TimeText(normal) + ".   Write e.g. 0:24, 24 or 2m.\nLeave empty to go back to normal.",
                HasOwnTime(name) ? Zone.TimeText(cur) : "");
            if (ans == null) return;
            if (ans.Trim().Length == 0)
            {
                if (!settings.CdOverride.Remove(key)) return;
                settings.Save();
                Toast.Popup(shown + ": back to the normal " + Zone.TimeText(normal), false);
            }
            else
            {
                int sec = ParseTime(ans);
                if (sec <= 0 || sec > 86400) { Toast.Popup("Couldn't read \"" + ans + "\" as a time.", true); return; }
                settings.CdOverride[key] = sec;
                settings.Save();
                Toast.Popup(shown + ": " + Zone.TimeText(sec) + " from now on", false);
            }
            RefreshMain();
        }

        public bool IsMuted(string key)
        {
            return settings.MuteKeys.Contains(Extra.Canon(key));
        }

        public void SetMuted(string key, bool muted)
        {
            string k = Extra.Canon(key);
            settings.MuteKeys.Remove(k);
            if (muted) settings.MuteKeys.Add(k);
            settings.Save();
        }

        // slots of timers that ran out and wait at 0:00
        HashSet<string> KeptSlots()
        {
            HashSet<string> ids = new HashSet<string>();
            foreach (Group g in running.Values)
            {
                if (!g.State.Done || !KeepAtZero(g.Key)) continue;
                foreach (Zone z in settings.Zones)
                {
                    if (z.KeyOnly) continue;   // switched-off slots too: their timer still runs (for the trackers)
                    if (z.ItemKey == g.Key) { ids.Add(z.Id); continue; }
                    if (z.Multi)
                        foreach (Zone.MultiAction a in z.ActionList)
                            if ((a.Name ?? "").Trim().ToLowerInvariant() == g.Key) { ids.Add(z.Id); break; }
                }
            }
            return ids;
        }

        bool KeepAtZero(string key)
        {
            if (settings.KeepAll || settings.KeepKeys.Contains(key)) return true;
            foreach (Zone z in settings.Zones)
            {
                if (z.ItemKey == key && z.KeepAtZero) return true;
                if (z.Multi && z.KeepAtZero)
                    foreach (Zone.MultiAction a in z.ActionList) if ((a.Name ?? "").Trim().ToLowerInvariant() == key) return true;
            }
            return false;
        }

        // slot on screen + where its timer box goes
        static Rectangle SlotOnScreen(Zone z, Rectangle client)
        {
            Rectangle r = z.RectIn(client.Size);
            r.Offset(client.Location);
            return r;
        }

        static Point TimerPos(Zone z, Rectangle client, Size box)
        {
            Rectangle s = SlotOnScreen(z, client);
            int stack = z.Parent != null ? z.ShownIndex * (box.Height + 2) : 0; // multi actions: below each other
            if (z.CustomPos) return new Point(s.X + z.OffX, s.Y + z.OffY + stack);
            int y = s.Y + (s.Height - box.Height) / 2 + stack;
            // beside the slot, on the side that points into the game area
            return z.AnchorRight ? new Point(s.X - box.Width - 4, y) : new Point(s.Right + 4, y);
        }

        // ================= TibiaWiki pictures =================

        readonly HashSet<string> wikiTried = new HashSet<string>();
        bool wikiBusy;

        // download TibiaWiki pictures (and nothing else) for timers that don't have one yet
        void FetchWikiPictures(bool userClicked)
        {
            if (!settings.WikiImages && !userClicked) return;
            if (wikiBusy) return;
            List<string> names = new List<string>();
            List<string> all = new List<string>();
            foreach (Zone z in settings.Zones)
            {
                all.Add(z.Name);
                foreach (Zone.MultiAction a in z.ActionList) all.Add(a.Name);
            }
            foreach (string raw in all)
            {
                string n = (raw ?? "").Trim();
                if (n.Length == 0 || names.Contains(n)) continue;
                if (File.Exists(Path.Combine(IconStore.Folder, Wiki.WikiFileFor(n)))) continue;
                using (Bitmap built = Wiki.CachedImage(n)) if (built != null) continue; // already built into the exe
                if (!userClicked && (wikiTried.Contains(n.ToLowerInvariant()) || Wiki.KnownMissing(n))) continue;
                names.Add(n);
            }
            if (names.Count == 0)
            {
                if (userClicked) Toast.Popup("All your timers already have a TibiaWiki picture (or none exists).", false);
                return;
            }
            wikiBusy = true;
            if (userClicked) Toast.Popup("Downloading " + names.Count + " picture(s) from TibiaWiki...", false);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                int ok = 0;
                List<string> missing = new List<string>();
                foreach (string n in names)
                {
                    wikiTried.Add(n.ToLowerInvariant());
                    try
                    {
                        WikiInfo wi = Wiki.Lookup(n);
                        if (wi != null && wi.ImageFile.Length > 0) ok++; else { missing.Add(n); Wiki.MarkMissing(n); }
                    }
                    catch { missing.Add(n); }
                }
                invoker.BeginInvoke((Action)(() =>
                {
                    wikiBusy = false;
                    if (ok > 0) { RefreshBoxes(); RefreshMain(); }
                    if (userClicked || ok > 0)
                        Toast.Popup("TibiaWiki: " + ok + " picture(s) downloaded." +
                            (missing.Count > 0 ? "\nNot found: " + string.Join(", ", missing.ToArray()) + "\n(the name must match the TibiaWiki page)" : ""), missing.Count > 0 && ok == 0);
                }));
            });
        }

        // ================= new windows =================

        public void ApplyLookSettings()
        {
            Look.Style = settings.Style;
            Look.Opacity = settings.BoxOpacity;
            Look.ShowIcon = settings.ShowIcon;
            Look.ShowName = settings.ShowName;
            Look.BarColor = Color.FromArgb(settings.BarColor);
            Look.WikiImages = settings.WikiImages;
            Look.DrainRight = settings.DrainRight;
            Look.IconShape = settings.IconShape;
            CurrentVolume = settings.Volume;
        }

        // rebuild every visible box with the new look
        void RefreshBoxes()
        {
            foreach (Group g in running.Values) { g.CloseAll(); EnsureBoxes(g); }
            if (moveMode) { ToggleMove(); ToggleMove(); }
        }

        void SetHideAll(bool on)
        {
            settings.HideAll = on;
            settings.Save();
            if (hideItem != null) hideItem.Checked = on;
            RefreshMain();
            Toast.Popup(on ? "Timers hidden (they keep running)." : "Timers visible again.", false);
        }

        void UpdateHideKeyText()
        {
            if (hideKeyItem == null) return;
            hideKeyItem.Text = "Hide-all hotkey: " + (settings.HideKey == Keys.None ? "none (click to set)" : new KeysConverter().ConvertToString(settings.HideKey | settings.HideMods));
        }

        void PickHideKey()
        {
            using (HotkeyForm f = new HotkeyForm(settings.HideKey == Keys.None ? "none" : new KeysConverter().ConvertToString(settings.HideKey | settings.HideMods)))
            {
                if (f.ShowDialog() != DialogResult.OK) return;
                settings.HideKey = f.PickedKey;
                settings.HideMods = f.PickedMods;
                settings.Save();
                hideWas = true;
                UpdateHideKeyText();
            }
        }

        void ShowHelp()
        {
            WhatsNewForm f = new WhatsNewForm("TibiaTimers - How to use", Help.Text);
            f.ClientSize = new Size(Math.Max(f.ClientSize.Width, 620), Math.Max(f.ClientSize.Height, 560));
            f.Show();
        }

        // ================= profiles =================

        void RebuildProfileMenu()
        {
            profileMenu.Text = "Profile: " + settings.Active;
            profileMenu.DropDownItems.Clear();
            foreach (string pn in settings.ProfileNames)
            {
                string name = pn;
                ToolStripMenuItem it = new ToolStripMenuItem(name + "  (" + settings.ProfileZones(name).Count + " timers)");
                it.Checked = name == settings.Active;
                it.Click += (s, e) => SwitchProfile(name);
                profileMenu.DropDownItems.Add(it);
            }
            profileMenu.DropDownItems.Add(new ToolStripSeparator());
            profileMenu.DropDownItems.Add("New profile...", null, (s, e) => NewProfile(false));
            profileMenu.DropDownItems.Add("Copy current to new profile...", null, (s, e) => NewProfile(true));
            profileMenu.DropDownItems.Add("Rename current...", null, (s, e) => RenameProfile());
            profileMenu.DropDownItems.Add("Delete current", null, (s, e) => DeleteProfile());
            profileMenu.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem auto = new ToolStripMenuItem("Switch by character name automatically");
            auto.Checked = settings.AutoProfile;
            auto.Click += (s, e) => { settings.AutoProfile = !settings.AutoProfile; settings.Save(); };
            profileMenu.DropDownItems.Add(auto);
        }

        // ---- name changes: a renamed character keeps its profile, bookings and exp ----
        readonly Dictionary<string, DateTime> renameChecked = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        void CheckRename(string ch)
        {
            // names we already know (by hand or from before) work right away, without asking tibia.com
            foreach (string[] kr in Settings.KnownRenames)
                if (string.Equals(kr[0], ch, StringComparison.OrdinalIgnoreCase))
                {
                    List<string> al;
                    if (!settings.CharAliases.TryGetValue(ch.ToLowerInvariant(), out al) || !al.Exists(a => string.Equals(a, kr[1], StringComparison.OrdinalIgnoreCase)))
                        ApplyRename(ch, new List<string>(new string[] { kr[1] }));
                }
            List<string> knownOld = settings.NamesOf(ch);
            knownOld.RemoveAt(0);
            if (knownOld.Count > 0 && settings.ProfileForChar(ch) != null && EmptyProfile(settings.ProfileForChar(ch))) ApplyRename(ch, knownOld);

            DateTime at;
            if (renameChecked.TryGetValue(ch, out at) && (DateTime.UtcNow - at).TotalHours < 12) return;
            renameChecked[ch] = DateTime.UtcNow;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<string> former = Presence.FormerNames(ch);
                Perf.Note("name check " + ch + ": " + (former == null ? "tibia.com didn't answer" : former.Count == 0 ? "no former names" : "was " + string.Join(", ", former.ToArray())));
                if (former == null) { invoker.BeginInvoke((Action)(() => renameChecked[ch] = DateTime.UtcNow.AddHours(-12).AddMinutes(10))); return; }
                if (former.Count == 0) return;
                try { invoker.BeginInvoke((Action)(() => ApplyRename(ch, former))); } catch { }
            });
        }

        void ApplyRename(string ch, List<string> former)
        {
            string key = ch.ToLowerInvariant();
            List<string> had;
            bool newAlias = !settings.CharAliases.TryGetValue(key, out had) || former.Exists(f => !had.Exists(h => string.Equals(h, f, StringComparison.OrdinalIgnoreCase)));
            List<string> merged = had != null ? new List<string>(had) : new List<string>();
            foreach (string f in former) if (!merged.Exists(h => string.Equals(h, f, StringComparison.OrdinalIgnoreCase))) merged.Add(f);
            settings.CharAliases[key] = merged;

            // its profile from before the name change
            string cur = settings.ProfileForChar(ch), old = null, oldName = null;
            foreach (string f in former)
            {
                string pf = settings.ProfileForChar(f);
                if (pf != null && pf != cur) { old = pf; oldName = f; break; }
            }
            bool moved = false;
            if (old != null && (cur == null || EmptyProfile(cur)))
            {
                settings.CharProfile[key] = old;
                if (cur != null && cur != old && EmptyProfile(cur) && settings.CharsOf(cur).Count == 0)
                {
                    // the empty profile made when the new name showed up isn't needed
                    if (settings.Active == cur) SwitchProfile(old, false);
                    settings.ProfileNames.Remove(cur);
                    settings.Profiles.Remove(cur);
                    settings.ExtraProfiles.Remove(cur);
                    settings.DockProfiles.Remove(cur);
                }
                if (string.Equals(lastCharacter, ch, StringComparison.OrdinalIgnoreCase) && settings.Active != old) SwitchProfile(old, false);
                moved = true;
            }
            if (newAlias || moved) settings.Save();
            Perf.Note("name change " + ch + ": profile now \"" + settings.ProfileForChar(ch) + "\"" + (moved ? " (moved from \"" + cur + "\")" : ""));
            if (moved) Toast.Popup(ch + " was " + oldName + " - it keeps that character's timers and settings (profile \"" + old + "\").", false);
            if (newAlias) RefreshBookings(true);
        }

        bool EmptyProfile(string p)
        {
            return settings.ProfileZones(p).Count == 0 && settings.ProfileExtras(p).Count == 0 && settings.ProfileDocks(p).Count == 0;
        }

        void SwitchProfile(string name) { SwitchProfile(name, true); }

        // byHand: picked by you - while playing a character (auto switching on), that character keeps using it
        void SwitchProfile(string name, bool byHand)
        {
            string ch = TibiaWindow.IsTibia(tibiaHwnd) ? TibiaWindow.Character(tibiaHwnd) : null;
            if (byHand && settings.AutoProfile && ch != null)
            {
                string before;
                settings.CharProfile.TryGetValue(ch.ToLowerInvariant(), out before);
                if (before != name)
                {
                    settings.CharProfile[ch.ToLowerInvariant()] = name;
                    settings.Save();
                    if (name != settings.Active) Toast.Popup(ch + " uses the profile \"" + name + "\" from now on.", false);
                }
            }
            if (name == settings.Active) return;
            if (moveMode) ToggleMove();
            StopAll();
            settings.ProfileZones(name);
            settings.Active = name;
            settings.Save();
            Toast.Popup("Profile: " + name + " (" + settings.Zones.Count + " timers)", false);
            RefreshMain();
        }

        static string Fingerprint(List<Zone> zones)
        {
            List<string> l = new List<string>();
            foreach (Zone z in zones) l.Add(z.Name + "|" + z.Key + "|" + z.Mods + "|" + z.Seconds + "|" + z.Actions);
            return string.Join("\n", l.ToArray());
        }

        // v1.14.0 gave every new character a copy of your setup - ask once which characters keep it, empty the rest
        void FixCopiedProfiles()
        {
            List<string> chars = new List<string>();
            foreach (KeyValuePair<string, string> kv in settings.CharProfile)
            {
                string pn = kv.Value;
                if (!settings.ProfileNames.Contains(pn) || settings.ProfileZones(pn).Count == 0) continue;
                if (pn == "Default" || settings.CharsOf(pn).Count > 1) continue; // never empty your original / a shared one
                string fp = Fingerprint(settings.ProfileZones(pn));
                foreach (string other in settings.ProfileNames)
                    if (other != pn && Fingerprint(settings.ProfileZones(other)) == fp) { chars.Add(kv.Key); break; }
            }
            settings.CopiesFixed = true;
            settings.Save();
            if (chars.Count == 0) return;

            Form f = new Form();
            f.Text = "TibiaTimers - characters";
            f.FormBorderStyle = FormBorderStyle.FixedDialog;
            f.MaximizeBox = false; f.MinimizeBox = false;
            f.StartPosition = FormStartPosition.CenterScreen;
            f.TopMost = true;
            f.BackColor = Color.FromArgb(18, 18, 21);
            f.ForeColor = Color.White;
            f.Font = new Font("Segoe UI", 10f);
            f.ClientSize = new Size(440, 150 + chars.Count * 24);
            Label l = new Label();
            l.Text = "Sorry - the last version copied your timers onto every new character.\n\nTick the characters that should KEEP your timers.\nAll others get a fresh, empty profile to set up.";
            l.Location = new Point(16, 12); l.Size = new Size(410, 84);
            f.Controls.Add(l);
            CheckedListBox list = new CheckedListBox();
            list.CheckOnClick = true;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Color.FromArgb(30, 30, 35); list.ForeColor = Color.White;
            list.Location = new Point(16, 100); list.Size = new Size(408, chars.Count * 24 + 4);
            foreach (string c in chars) list.Items.Add(System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(c));
            f.Controls.Add(list);
            Button ok = new Button();
            ok.Text = "OK"; ok.DialogResult = DialogResult.OK;
            ok.FlatStyle = FlatStyle.Flat; ok.BackColor = Color.FromArgb(242, 140, 40); ok.ForeColor = Color.Black;
            ok.Size = new Size(100, 32); ok.Location = new Point(324, f.ClientSize.Height - 44);
            f.Controls.Add(ok);
            f.AcceptButton = ok;
            if (f.ShowDialog() != DialogResult.OK) { f.Dispose(); return; }
            int cleared = 0;
            for (int i = 0; i < chars.Count; i++)
            {
                if (list.GetItemChecked(i)) continue;
                string pn = settings.CharProfile[chars[i]];
                settings.ProfileZones(pn).Clear();
                settings.ProfileExtras(pn).Clear();
                settings.ProfileDocks(pn).Clear();
                cleared++;
            }
            f.Dispose();
            StopAll();
            settings.Save();
            RefreshMain();
            if (cleared > 0) Toast.Popup(cleared + " character profile" + (cleared == 1 ? "" : "s") + " emptied - set them up when you play them.", false);
        }

        // a full copy: slots, timer boxes / trackers, docks
        void CopyProfile(string from, string to)
        {
            List<Zone> list = settings.ProfileZones(to);
            Dictionary<string, string> ids = new Dictionary<string, string>();
            foreach (Zone z in settings.ProfileZones(from))
            {
                Zone c = z.Clone(); c.Id = Guid.NewGuid().ToString("N");
                ids[z.Id] = c.Id;
                list.Add(c);
            }
            Dictionary<string, string> exIds = new Dictionary<string, string>();
            foreach (Extra ex in settings.ProfileExtras(from))
            {
                Extra c = new Extra(); c.Name = ex.Name; c.X = ex.X; c.Y = ex.Y; c.H = ex.H; c.Track = ex.Track; c.Always = ex.Always; c.Off = ex.Off;
                exIds[ex.Id] = c.Id;
                settings.ProfileExtras(to).Add(c);
            }
            foreach (Dock d in settings.ProfileDocks(from))
            {
                Dock c = new Dock(); c.X = d.X; c.Y = d.Y; c.H = d.H;
                foreach (string m in d.Members)
                {
                    // members are "z:<slot id>[#n]" or "x:<box id>" - point them at the copies
                    string nm = m;
                    if (m.StartsWith("z:"))
                    {
                        string rest = m.Substring(2), tail = "";
                        int hash = rest.IndexOf('#');
                        if (hash >= 0) { tail = rest.Substring(hash); rest = rest.Substring(0, hash); }
                        string nid; if (ids.TryGetValue(rest, out nid)) nm = "z:" + nid + tail;
                    }
                    else if (m.StartsWith("x:")) { string nid; if (exIds.TryGetValue(m.Substring(2), out nid)) nm = "x:" + nid; }
                    c.Members.Add(nm);
                }
                settings.ProfileDocks(to).Add(c);
            }
        }

        void NewProfile(bool copy)
        {
            string suggestion = lastCharacter ?? "";
            if (suggestion.Length > 0 && settings.ProfileNames.Contains(suggestion)) suggestion = "";
            string name = InputForm.Ask("New profile", "Name for the new profile.\nTip: use your character's name and TibiaTimers switches to it by itself when you play that character.", suggestion);
            name = Settings.CleanName(name);
            if (name.Length == 0) return;
            if (settings.ProfileNames.Contains(name)) { Toast.Popup("A profile called \"" + name + "\" already exists.", true); return; }
            if (copy)
            {
                CopyProfile(settings.Active, name);
                try { if (File.Exists(PictureData.FileFor(settings.Active))) File.Copy(PictureData.FileFor(settings.Active), PictureData.FileFor(name), true); } catch { }
            }
            else settings.ProfileZones(name);
            SwitchProfile(name);
        }

        void RenameProfile()
        {
            string old = settings.Active;
            string name = Settings.CleanName(InputForm.Ask("Rename profile", "New name for \"" + old + "\":", old));
            if (name.Length == 0 || name == old) return;
            if (settings.ProfileNames.Contains(name)) { Toast.Popup("A profile called \"" + name + "\" already exists.", true); return; }
            List<Zone> list = settings.ProfileZones(old);
            settings.Profiles.Remove(old);
            settings.Profiles[name] = list;
            List<Extra> extras = settings.ProfileExtras(old);
            settings.ExtraProfiles.Remove(old);
            settings.ExtraProfiles[name] = extras;
            List<Dock> docks = settings.ProfileDocks(old);
            settings.DockProfiles.Remove(old);
            settings.DockProfiles[name] = docks;
            foreach (string k in new List<string>(settings.CharProfile.Keys)) if (settings.CharProfile[k] == old) settings.CharProfile[k] = name;
            settings.ProfileNames[settings.ProfileNames.IndexOf(old)] = name;
            try { if (File.Exists(PictureData.FileFor(old)) && !File.Exists(PictureData.FileFor(name))) File.Move(PictureData.FileFor(old), PictureData.FileFor(name)); } catch { }
            settings.Active = name;
            settings.Save();
            Toast.Popup("Renamed to " + name + ".", false);
        }

        void DeleteProfile()
        {
            if (settings.ProfileNames.Count <= 1) { Toast.Popup("That's your only profile - can't delete it.", true); return; }
            string old = settings.Active;
            if (MessageBox.Show("Delete the profile \"" + old + "\" and its " + settings.Zones.Count + " timers?", "TibiaTimers",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            int idx = settings.ProfileNames.IndexOf(old);
            string next = settings.ProfileNames[idx == 0 ? 1 : idx - 1];
            SwitchProfile(next, false);
            settings.ProfileNames.Remove(old);
            settings.Profiles.Remove(old);
            settings.ExtraProfiles.Remove(old);
            settings.DockProfiles.Remove(old);
            foreach (string k in new List<string>(settings.CharProfile.Keys)) if (settings.CharProfile[k] == old) settings.CharProfile.Remove(k);
            settings.Save();
        }

        // type + minimum length filters from the tray menu
        // does this slot / action show its own timer box? (trackers and copies show anyway)
        bool OwnBox(Zone z)
        {
            if (z.HideBox) return false;
            Zone top = z.Parent ?? z;
            if (top.Disabled || top.HideBox) return false;
            if (z.Parent != null) return (z.IsSpell ? settings.ShowSpells : settings.ShowItems) && z.Seconds >= settings.MinSeconds;
            return Wanted(z);
        }

        bool Wanted(Zone z)
        {
            if (z.Disabled) return false;
            if (z.IsSpell ? !settings.ShowSpells : !settings.ShowItems) return false;
            return z.Seconds >= settings.MinSeconds;
        }

        void FlashOutline(Zone z)
        {
            if (outlines != null && outlines.Visible) outlines.Flash(z.Id);
        }

        // same item name = same timer, no matter which slot you used
        readonly CooldownTracker cooldowns = new CooldownTracker();
        readonly Dictionary<string, Zone> actionZones = new Dictionary<string, Zone>();

        // helper zone that shows one action of a multi action (stacked under the slot's timer spot)
        Zone ActionZone(Zone multi, int i, Zone.MultiAction a)
        {
            string id = multi.Id + "#" + i;
            Zone z;
            if (!actionZones.TryGetValue(id, out z) || z.Name != a.Name || z.Seconds != a.Seconds || z.Parent != multi)
            {
                z = multi.Clone();
                z.Id = id;
                z.Name = a.Name; z.Seconds = a.Seconds; z.Kind = a.IsSpell ? "spell" : "item";
                z.Multi = false; z.Actions = ""; z.OnClick = false; z.Key = Keys.None;
                LearnedIcon li = IconStore.Find(a.Name);
                z.Icon = li != null ? li.File : "";
                z.Parent = multi; z.StackIndex = i; z.ShownIndex = 0;
                if (z.BoxH <= 0) z.BoxH = Math.Max(24, Math.Min(90, multi.H));
                actionZones[id] = z;
            }
            else
            {
                // keep position / size settings in sync with the slot
                z.CustomPos = multi.CustomPos; z.OffX = multi.OffX; z.OffY = multi.OffY; z.BoxH = multi.BoxH;
                z.X = multi.X; z.Y = multi.Y; z.W = multi.W; z.H = multi.H; z.RefW = multi.RefW; z.RefH = multi.RefH;
                z.AnchorRight = multi.AnchorRight; z.AnchorBottom = multi.AnchorBottom;
                z.Sound = multi.Sound; z.WarnSec = multi.WarnSec; z.WarnSound = multi.WarnSound; z.KeepAtZero = multi.KeepAtZero;
            }
            return z;
        }

        // a click / key on a slot
        // clicks near your slots, for finding out why one doesn't start its timer (input.log, settings folder)
        void LogClick(Point cp, Size client)
        {
            try
            {
                Zone best = null; int bestD = int.MaxValue; bool inside = false;
                foreach (Zone z in settings.Zones)
                {
                    Rectangle r = z.RectIn(client);
                    if (r.Contains(cp)) { best = z; inside = true; break; }
                    int dx = Math.Max(0, Math.Max(r.Left - cp.X, cp.X - r.Right)), dy = Math.Max(0, Math.Max(r.Top - cp.Y, cp.Y - r.Bottom));
                    int d = Math.Max(dx, dy);
                    if (d < bestD) { bestD = d; best = z; }
                }
                if (best == null || (!inside && bestD > 60)) return;   // nowhere near a slot
                Rectangle br = best.RectIn(client);
                string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  click at " + cp.X + "," + cp.Y + " (Tibia " + client.Width + "x" + client.Height + ") " +
                              (inside ? "ON " : bestD + " px next to ") + best.Name + " [" + br.X + "," + br.Y + " " + br.Width + "x" + br.Height + "]" +
                              (best.OnClick ? "" : " - clicks are off for this slot") + (best.Disabled ? " - switched off (feeds trackers)" : "") + "  id " + best.Id.Substring(0, 6);
                string f = Path.Combine(Settings.Dir, "input.log");
                FileInfo fi = new FileInfo(f);
                if (fi.Exists && fi.Length > 200000) File.Delete(f);
                File.AppendAllText(f, line + Environment.NewLine);
            }
            catch { }
        }

        void Trigger(Zone z)
        {
            if (z.Multi)
            {
                List<Zone.MultiAction> acts = z.ActionList;
                for (int i = 0; i < acts.Count; i++)
                {
                    Zone.MultiAction a = acts[i];
                    if (!cooldowns.Ready(a.Name, a.Seconds, a.IsSpell)) continue;
                    cooldowns.Use(a.Name, a.Seconds, a.IsSpell);
                    StartTimer(ActionZone(z, i, a));
                    lastInput += "  (" + (i + 1) + ". " + a.Name + ")";
                    return;
                }
                lastInput += "  (all on cooldown - nothing used)";
                return;
            }
            cooldowns.Use(z.Name, z.Seconds, z.IsSpell);
            StartTimer(z);
        }

        void StartTimer(Zone z)
        {
            Group g;
            if (running.TryGetValue(z.ItemKey, out g))
            {
                if (!g.State.Done && !z.Restart) return; // still running and set to ignore
                if (!OwnBox(g.Zone) && OwnBox(z)) g.Zone = z;
                g.State.Start(Secs(z.ItemKey, z.Seconds));
                EnsureBoxes(g);
                return;
            }
            g = new Group();
            g.Key = z.ItemKey;
            g.Zone = z;
            g.State.Start(Secs(z.ItemKey, z.Seconds));
            running[g.Key] = g;
            EnsureBoxes(g);
        }

        TimerWindow NewBox(Zone z, TimerState st, Extra ex, bool preview)
        {
            TimerWindow w = new TimerWindow(z, st, ex, preview);
            w.DragStarted = OnDragStarted;
            w.Moved = OnMoved;
            w.Dropped = OnDropped;
            w.Resized = OnResized;
            w.Resizing = OnResizing;
            w.RightClicked = OnRightClicked;
            if (preview || moveMode) w.SetClickThrough(false);
            return w;
        }

        // box next to the slot (unless hidden) + one per copy of this item
        void EnsureBoxes(Group g)
        {
            bool own = OwnBox(g.Zone);
            if (own && (g.Main == null || g.Main.IsDisposed)) g.Main = NewBox(g.Zone, g.State, null, false);
            if (!own && g.Main != null && !g.Main.IsDisposed) { g.Main.Close(); g.Main = null; }
            foreach (TimerWindow c in g.Copies) if (!c.IsDisposed && c.Extra.Off) c.Close();
            g.Copies.RemoveAll(c => c.IsDisposed || !settings.Extras.Contains(c.Extra) || c.Extra.Off);
            foreach (Extra ex in settings.Extras)
            {
                if (ex.Off || Extra.Canon(ex.Name) != Extra.Canon(g.Key)) continue;
                CloseIdle(ex); // the tracker becomes the running timer
                bool has = false;
                foreach (TimerWindow c in g.Copies) if (c.Extra == ex) has = true;
                if (!has) g.Copies.Add(NewBox(g.Zone, g.State, ex, false));
            }
        }

        void OnResizing(TimerWindow w)
        {
            Dock d = DockOf(w);
            if (d != null) d.H = w.Height; // others in the column take it on the next tick (saved on release)
            if (w.Zone.Parent != null) w.Zone.Parent.BoxH = w.Height; // multi-action column too
        }

        void OnResized(TimerWindow w)
        {
            Dock d = DockOf(w);
            if (d != null) d.H = w.Height; // the whole column takes the new size
            if (w.Extra != null) w.Extra.H = w.Height;
            else
            {
                w.Zone.BoxH = w.Height;
                if (w.Zone.Parent != null) w.Zone.Parent.BoxH = w.Height;
            }
            settings.Save();
        }

        // ---- running timers survive updates and restarts (running.txt in the settings folder) ----
        string runningSaved = null;
        DateTime runningSavedAt = DateTime.MinValue;

        void SaveRunning(bool now)
        {
            if (!now && (DateTime.UtcNow - runningSavedAt).TotalMilliseconds < 1000) return;
            runningSavedAt = DateTime.UtcNow;
            StringBuilder sb = new StringBuilder();
            foreach (Group g in running.Values)
            {
                if (g.Zone == null) continue;
                TimerState st = g.State;
                sb.Append(g.Key).Append('\t').Append(g.Zone.Id).Append('\t').Append(st.StartUtc.Ticks).Append('\t').Append(st.EndUtc.Ticks)
                  .Append('\t').Append(st.Done ? "1" : "0").Append('\t').Append(st.DoneUtc.Ticks).Append('\t').Append(st.Paused ? "1" : "0")
                  .Append('\t').Append(st.PausedLeft.Ticks).Append('\t').Append(st.Warned ? "1" : "0").Append('\n');
            }
            string text = sb.ToString();
            if (text == runningSaved) return;
            try
            {
                File.WriteAllText(Path.Combine(Settings.Dir, "running.txt"), text);
                runningSaved = text;
            }
            catch { }
        }

        void RestoreRunning()
        {
            try
            {
                string f = Path.Combine(Settings.Dir, "running.txt");
                if (!File.Exists(f)) return;
                DateTime now = DateTime.UtcNow;
                foreach (string line in File.ReadAllLines(f))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 9) continue;
                    string key = p[0], zid = p[1];
                    TimerState st = new TimerState();
                    st.StartUtc = new DateTime(long.Parse(p[2]), DateTimeKind.Utc);
                    st.EndUtc = new DateTime(long.Parse(p[3]), DateTimeKind.Utc);
                    st.Done = p[4] == "1";
                    st.DoneUtc = new DateTime(long.Parse(p[5]), DateTimeKind.Utc);
                    st.Paused = p[6] == "1";
                    st.PausedLeft = new TimeSpan(long.Parse(p[7]));
                    st.Warned = p[8] == "1";
                    // still useful? running, or waiting at 0:00 because you want it kept
                    bool over = !st.Paused && st.EndUtc <= now;
                    if ((over || st.Done) && !KeepAtZero(key)) continue;
                    if ((over || st.Done) && (now - (st.Done ? st.DoneUtc : st.EndUtc)).TotalHours > 12) continue;
                    Zone z = null;
                    int hash = zid.IndexOf('#');
                    if (hash > 0)
                    {
                        int idx;
                        foreach (Zone mz in settings.Zones)
                            if (mz.Id == zid.Substring(0, hash) && mz.Multi && int.TryParse(zid.Substring(hash + 1), out idx) && idx < mz.ActionList.Count)
                                z = ActionZone(mz, idx, mz.ActionList[idx]);
                    }
                    if (z == null) foreach (Zone c in settings.Zones) if (c.Id == zid) { z = c; break; }
                    if (z == null) foreach (Zone c in settings.Zones) if (c.ItemKey == key) { z = c; break; }
                    if (z == null) continue;   // that slot isn't in this profile any more
                    Group g = new Group();
                    g.Key = key; g.Zone = z; g.State = st;
                    running[key] = g;
                    EnsureBoxes(g);
                }
            }
            catch { }
        }

        public void StopAll()
        {
            foreach (Group g in running.Values) g.CloseAll();
            foreach (TimerWindow iw in idle.Values) if (!iw.IsDisposed) iw.Close();
            idle.Clear();
            running.Clear();
        }

        // ---- Ctrl + right-click on a timer box ----
        bool menuOpen; // our menu takes the focus from Tibia - keep the timers visible meanwhile

        void OnRightClicked(TimerWindow w)
        {
            ContextMenuStrip m = new ContextMenuStrip();
            Dictionary<ToolStripItem, Action> act = new Dictionary<ToolStripItem, Action>();
            Action<string, Action> add = (text, a) => { ToolStripItem it = m.Items.Add(text); act[it] = a; };

            ToolStripMenuItem title = new ToolStripMenuItem(w.Zone.Name + (w.Extra != null ? "  (copy)" : ""));
            title.Enabled = false;
            title.Font = new Font(title.Font, FontStyle.Bold);
            m.Items.Add(title);
            m.Items.Add(new ToolStripSeparator());
            string key = w.Zone.ItemKey;
            bool keepOn = KeepAtZero(key);
            ToolStripMenuItem keep = new ToolStripMenuItem("Keep showing at 0:00 as a reminder");
            keep.Checked = keepOn;
            m.Items.Add(keep);
            act[keep] = () => SetKeepAtZero(key, !keepOn);
            ToolStripMenuItem own = new ToolStripMenuItem("Change cooldown time..." + (HasOwnTime(key) ? "  (yours: " + Zone.TimeText(Secs(key, 0)) + ")" : ""));
            m.Items.Add(own);
            DbEntry de0 = GameDb.Find(w.Zone.Name);
            int normal0 = de0 != null ? de0.Shown : w.Zone.Seconds;
            act[own] = () => AskOwnTime(key, normal0, null);
            bool muted = IsMuted(key);
            ToolStripMenuItem snd = new ToolStripMenuItem("Sound for this timer");
            snd.Checked = !muted;
            m.Items.Add(snd);
            act[snd] = () => { SetMuted(key, !muted); Toast.Popup((muted ? "Sound on: " : "Sound off: ") + w.Zone.Name, false); RefreshMain(); };
            if (w.Extra != null)
            {
                Extra ex = w.Extra;
                bool tr = ex.Always;
                ToolStripMenuItem always = new ToolStripMenuItem("Always show (0:00 when ready)");
                always.Checked = tr;
                m.Items.Add(always);
                act[always] = () => { ex.Always = !tr; settings.Save(); RefreshMain(); };
            }
            add("Duplicate this timer box", () => DuplicateBox(w));
            add("Remove this timer box", () => RemoveBox(w));
            if (DockOf(w) != null) add("Undock", () => Undock(w, true));
            if (!w.Preview)
            {
                if (w.State.Paused) add("Resume", () => w.State.Resume());
                else if (!w.State.Done) add("Pause", () => w.State.Pause());
                add("Stop this timer", () => StopGroup(key));
            }
            // ItemClicked always fires (an item's own Click can get lost when Tibia has the focus)
            m.ItemClicked += (s, e) =>
            {
                Action a;
                if (e.ClickedItem == null || !act.TryGetValue(e.ClickedItem, out a)) return;
                m.Close(ToolStripDropDownCloseReason.ItemClicked);
                invoker.BeginInvoke(a);
            };
            m.Closed += (s, e) =>
            {
                invoker.BeginInvoke((Action)(() =>
                {
                    menuOpen = false;
                    if (tibiaHwnd != IntPtr.Zero) SetForegroundWindow(tibiaHwnd); // back to the game
                    m.Dispose();
                }));
            };
            menuOpen = true;
            m.Show(Cursor.Position);
        }

        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);

        void DuplicateBox(TimerWindow w)
        {
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty) return;
            Extra ex = new Extra();
            ex.Name = w.Zone.Name;
            ex.X = w.Left - client.X + 20;
            ex.Y = w.Top - client.Y + w.Height + 6;
            ex.H = w.Height;
            settings.Extras.Add(ex);
            settings.Save();

            Group g;
            if (running.TryGetValue(w.Zone.ItemKey, out g)) EnsureBoxes(g);
            else if (moveMode) previews.Add(NewBox(w.Zone, new TimerState(), ex, true));
            Toast.Popup("Copy added. Hold Ctrl and drag it where you want it.", false);
        }

        void RemoveBox(TimerWindow w)
        {
            if (w.Extra != null)
            {
                settings.Extras.Remove(w.Extra);
                settings.Save();
                CloseIdle(w.Extra);
                w.Close();
                return;
            }
            // the box next to the slot
            bool hasCopies = false;
            foreach (Extra ex in settings.Extras) if (Extra.Canon(ex.Name) == Extra.Canon(w.Zone.ItemKey)) hasCopies = true;
            if (!hasCopies && MessageBox.Show("This is the only box for \"" + w.Zone.Name + "\".\n\nHide it? The timer still runs, you just won't see it.\n" +
                    "To get it back: set up timers, click the slot, tick 'Show the timer box next to this slot'.",
                    "TibiaTimers", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2, MessageBoxOptions.DefaultDesktopOnly) != DialogResult.Yes) return;
            foreach (Zone z in settings.Zones) if (z.ItemKey == w.Zone.ItemKey) z.HideBox = true;
            settings.Save();
            w.Close();
        }

        void SetKeepAtZero(string key, bool on)
        {
            foreach (Zone z in settings.Zones) if (z.ItemKey == key) z.KeepAtZero = on;
            settings.KeepKeys.Remove(key);
            if (on) settings.KeepKeys.Add(key);
            else
                foreach (Zone z in settings.Zones) // a multi slot that had it on for all its actions
                    if (z.Multi && z.KeepAtZero)
                        foreach (Zone.MultiAction a in z.ActionList)
                            if ((a.Name ?? "").Trim().ToLowerInvariant() == key) z.KeepAtZero = false;
            foreach (Zone hz in actionZones.Values) if (hz.ItemKey == key) hz.KeepAtZero = on;
            settings.Save();
            Toast.Popup(on ? "It stays at 0:00 until you use it again." : "It disappears a few seconds after reaching 0:00.", false);
        }

        void StopGroup(string key)
        {
            Group g;
            if (!running.TryGetValue(key, out g)) return;
            g.CloseAll();
            running.Remove(key);
        }

        // ================= setup =================

        void OpenSetup()
        {
            string f = NewestImage(settings.Folder);
            if (f == null)
            {
                MessageBox.Show("No Tibia screenshot found in:\n" + settings.Folder +
                    "\n\nTake a screenshot in Tibia first (Tibia's own screenshot hotkey), or pick one in the next window.",
                    "TibiaTimers", MessageBoxButtons.OK, MessageBoxIcon.Information);
                OpenSetupPick();
                return;
            }
            OpenSetupFile(f);
        }

        void OpenSetupPick()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Pick a Tibia screenshot that shows your action bars";
                dlg.Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp";
                if (Directory.Exists(settings.Folder)) dlg.InitialDirectory = settings.Folder;
                if (dlg.ShowDialog() == DialogResult.OK) OpenSetupFile(dlg.FileName);
            }
        }

        void OpenSetupFile(string path)
        {
            if (setupOpen) return;
            Bitmap shot;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (Image tmp = Image.FromStream(fs))
                    shot = new Bitmap(tmp);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Couldn't open that screenshot: " + ex.Message, "TibiaTimers");
                return;
            }

            if (moveMode) ToggleMove();
            setupOpen = true;
            try
            {
                using (SetupForm f = new SetupForm(shot, settings.Zones, Path.GetFileName(path)))
                {
                    if (f.ShowDialog() == DialogResult.OK)
                    {
                        settings.Zones = f.Zones;
                        settings.Save();
                        // running timers keep going if their item still has a slot
                        List<string> gone = new List<string>();
                        foreach (Group g in running.Values)
                        {
                            Zone nz = null;
                            foreach (Zone z in settings.Zones) if (z.Id == g.Zone.Id) nz = z;
                            if (nz == null) foreach (Zone z in settings.Zones) if (z.ItemKey == g.Key) { nz = z; break; }
                            if (nz == null) { g.CloseAll(); gone.Add(g.Key); continue; }
                            g.Zone = nz;
                            foreach (TimerWindow tw in g.Windows) tw.Zone = nz;
                            EnsureBoxes(g);
                        }
                        foreach (string k in gone) running.Remove(k);
                        outlinesUntil = DateTime.UtcNow.AddSeconds(20);
                        RefreshMain();
                        FetchWikiPictures(false);
                        Toast.Popup(settings.Zones.Count + " timer" + (settings.Zones.Count == 1 ? "" : "s") +
                            " ready.\nGo back to Tibia: for 20 seconds you'll see outlines where your slots are\n(they flash green when you use one).", false);
                    }
                }
            }
            finally
            {
                setupOpen = false;
                shot.Dispose();
            }
        }

        static string NewestImage(string folder)
        {
            try
            {
                DirectoryInfo dir = new DirectoryInfo(folder);
                if (!dir.Exists) return null;
                string newest = null;
                DateTime best = DateTime.MinValue;
                foreach (FileInfo fi in dir.EnumerateFiles("*", SearchOption.AllDirectories))
                {
                    if (Array.IndexOf(ImageExts, fi.Extension.ToLowerInvariant()) < 0) continue;
                    DateTime t = fi.LastWriteTimeUtc;
                    if (t >= best) { best = t; newest = fi.FullName; }
                }
                return newest;
            }
            catch { return null; }
        }

        // ================= moving timer boxes =================

        void ToggleMove()
        {
            if (!moveMode)
            {
                if (settings.Zones.Count == 0)
                {
                    Toast.Popup("Set up some timers first (double-click the tray icon).", true);
                    return;
                }
                if (TibiaWindow.ClientArea(tibiaHwnd).IsEmpty)
                {
                    Toast.Popup("Click into Tibia once so TibiaTimers knows where it is, then try again.", true);
                    return;
                }
                moveMode = true;
                List<string> doneCopies = new List<string>();
                foreach (Zone z in settings.Zones)
                {
                    if (running.ContainsKey(z.ItemKey)) continue; // real timer already showing
                    if (!z.HideBox) previews.Add(NewBox(z, new TimerState(), null, true));
                    if (doneCopies.Contains(z.ItemKey)) continue;
                    doneCopies.Add(z.ItemKey);
                    foreach (Extra ex in settings.Extras)
                        if (ex.Name.Trim().ToLowerInvariant() == z.ItemKey) previews.Add(NewBox(z, new TimerState(), ex, true));
                }
                Toast.Popup("Drag the timers where you want them.\nThen press 'Done moving' in the TibiaTimers window.", false);
            }
            else
            {
                moveMode = false;
                foreach (TimerWindow pv in previews) if (!pv.IsDisposed) pv.Close();
                previews.Clear();
                settings.Save();
                Toast.Popup("Timer positions saved.", false);
            }
        }

        void OnDropped(TimerWindow w)
        {
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty) return;
            if (draggingDock != null) { draggingDock = null; settings.Save(); return; } // moved a whole column
            if (DockOf(w) == null && TrySnap(w, client)) { Toast.Popup("Docked. Ctrl+drag moves the column, Ctrl+Shift+drag pulls one out.", false); return; }
            StorePosition(w);
            settings.Save();
        }

        void StorePosition(TimerWindow w)
        {
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty) return;
            if (w.Extra != null)
            {
                w.Extra.X = w.Left - client.X;
                w.Extra.Y = w.Top - client.Y;
                return;
            }
            Zone target = w.Zone.Parent ?? w.Zone; // multi actions move with their slot
            Rectangle s = SlotOnScreen(target, client);
            int stack = w.Zone.Parent != null ? w.Zone.ShownIndex * (w.Height + 2) : 0;
            target.CustomPos = true;
            target.OffX = w.Left - s.X;
            target.OffY = w.Top - s.Y - stack;
            if (w.Zone != target) { w.Zone.CustomPos = true; w.Zone.OffX = target.OffX; w.Zone.OffY = target.OffY; }
        }

        void ResetPositions()
        {
            foreach (Zone z in settings.Zones) { z.CustomPos = false; z.OffX = 0; z.OffY = 0; }
            settings.Save();
            Toast.Popup("All timers are back next to their slots.", false);
        }

        // ================= misc =================

        void ChooseFolder()
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "Pick your Tibia screenshot folder";
                if (Directory.Exists(settings.Folder)) dlg.SelectedPath = settings.Folder;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    settings.Folder = dlg.SelectedPath;
                    settings.Save();
                }
            }
        }

        static bool IsAutostartOn()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                    return k != null && k.GetValue(AppName) != null;
            }
            catch { return false; }
        }

        void SetAutostart(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (on) k.SetValue(AppName, "\"" + Application.ExecutablePath + "\"");
                    else if (k.GetValue(AppName) != null) k.DeleteValue(AppName);
                }
            }
            catch (Exception ex) { Toast.Popup("Couldn't change autostart: " + ex.Message, true); }
        }

        void CheckForUpdates(bool manual)
        {
            if (updating) return;
            updating = true;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    Version v;
                    string url;
                    if (!Updater.TryGetNewer(out v, out url))
                    {
                        if (manual) ShowBox("You're on the newest version (v" + Updater.CurrentText + ").", MessageBoxIcon.Information);
                        return;
                    }
                    // automatic updates never happen while you're playing: wait until Tibia isn't the active window
                    if (!manual) while (TibiaWindow.IsTibia(TibiaWindow.Foreground)) Thread.Sleep(20000);
                    invoker.BeginInvoke((Action)(() => Toast.Popup("Updating to v" + v.Major + "." + v.Minor + "." + v.Build + "...", false)));
                    Updater.DownloadAndSwap(url);
                    invoker.BeginInvoke((Action)ExitApp);
                }
                catch (UnauthorizedAccessException)
                {
                    if (manual) ShowBox("Can't update here - move TibiaTimers.exe to a normal folder (not Program Files).", MessageBoxIcon.Warning);
                }
                catch (System.Net.WebException ex)
                {
                    System.Net.HttpWebResponse r = ex.Response as System.Net.HttpWebResponse;
                    if (manual && r != null && r.StatusCode == System.Net.HttpStatusCode.NotFound)
                        ShowBox("No release found on GitHub yet (github.com/" + Updater.Repo + ").", MessageBoxIcon.Warning);
                    else if (manual)
                        ShowBox("Update check failed: " + ex.Message, MessageBoxIcon.Warning);
                }
                catch (Exception ex)
                {
                    if (manual) ShowBox("Update check failed: " + ex.Message, MessageBoxIcon.Warning);
                }
                finally { updating = false; }
            });
        }

        void ShowBox(string text, MessageBoxIcon icon)
        {
            invoker.BeginInvoke((Action)(() =>
                MessageBox.Show(text, "TibiaTimers", MessageBoxButtons.OK, icon,
                    MessageBoxDefaultButton.Button1, MessageBoxOptions.DefaultDesktopOnly)));
        }

        // ================= booked spawns (Tibia Bestiary) =================
        BookingsWindow bookWin;
        public List<BookingInfo> bookings = new List<BookingInfo>();
        public string bookingsStatus = "Off";
        DateTime bookingsChecked = DateTime.MinValue, bookingsFileTime = DateTime.MinValue;
        string bookingsReadFrom = "";
        volatile bool bookingsReading;

        public string BookingsPath()
        {
            if (!string.IsNullOrEmpty(settings.BookingsFile) && File.Exists(settings.BookingsFile)) return settings.BookingsFile;
            return BestiaryBookings.FindFile();
        }

        // which TibiaLoot board: yours, or the one Tibia Bestiary uses
        public string LootServer()
        {
            if (settings.LootServer.Length > 0) return settings.LootServer;
            if (bestiaryServer == null)
            {
                bestiaryServer = "";
                try
                {
                    string f = BookingsPath();
                    if (f != null)
                    {
                        string txt;
                        using (FileStream fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                        using (StreamReader sr = new StreamReader(fs, Encoding.UTF8)) txt = sr.ReadToEnd();
                        System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(txt, "\"bookingServer\"\\s*:\\s*\"(\\d+)\"");
                        if (m.Success) bestiaryServer = m.Groups[1].Value;
                    }
                }
                catch { }
            }
            return bestiaryServer;
        }
        string bestiaryServer;
        public string bookingsBoardName = "";
        string bookingsChar = "";
        public string BookingsCharacter { get { return playingChar; } }

        // ask TibiaLoot for the character you're playing: every 3 minutes, and right away when you switch character
        public void RefreshBookings(bool force)
        {
            if (!settings.BookingsOn || bookingsReading) return;
            string ch = playingChar;
            // the character you play + the ones you always want to see (not twice if you play one of them)
            List<string> owners = new List<string>();
            if (!string.IsNullOrEmpty(ch)) owners.Add(ch);
            foreach (string a in settings.BookAlso)
            {
                bool same = false;
                foreach (string o in owners) foreach (string n in settings.NamesOf(o)) if (string.Equals(n, a, StringComparison.OrdinalIgnoreCase)) same = true;
                foreach (string n in settings.NamesOf(a)) if (!string.IsNullOrEmpty(ch) && string.Equals(n, ch, StringComparison.OrdinalIgnoreCase)) same = true;
                if (!same) owners.Add(a);
            }
            string ownersKey = string.Join("|", owners.ToArray());
            bool changed = ownersKey != bookingsChar;
            if (!force && !changed && (DateTime.UtcNow - bookingsChecked).TotalSeconds < 60) return;   // new / moved bookings show up within a minute
            if (!force && !changed && bookingsStatus.StartsWith("Couldn't") && (DateTime.UtcNow - bookingsChecked).TotalMinutes < 1) return;
            bookingsChecked = DateTime.UtcNow;
            if (owners.Count == 0)
            {
                bookings = new List<BookingInfo>();
                bookingsChar = "";
                bookingsStatus = "Log in with a character (and click into Tibia once)";
                return;
            }
            string server = LootServer();
            if (string.IsNullOrEmpty(server))
            {
                bookingsStatus = "Set your TibiaLoot reservation board below";
                return;
            }
            if (changed) bookings = new List<BookingInfo>();
            bookingsChar = ownersKey;
            bookingsReading = true;
            bool wantNeighbors = settings.BookPrev || settings.BookNext;
            bool wantPic = settings.BookPic, wantExp = settings.BookExp;
            List<string> names = new List<string>();                    // all names whose bookings count
            Dictionary<string, List<string>> namesOf = new Dictionary<string, List<string>>();
            foreach (string o in owners) { namesOf[o] = settings.NamesOf(o); names.AddRange(namesOf[o]); }
            string expDays = settings.BookExpDays;
            string huntsFile = null;
            try { huntsFile = BookingsPath(); } catch { }
            string spotDir = Path.Combine(IconStore.Folder, "spots");
            string bestiarySpots = null;
            try { string bf = BookingsPath(); if (bf != null) bestiarySpots = Path.Combine(Path.GetDirectoryName(bf), "cache", "spots"); } catch { }
            ThreadPool.QueueUserWorkItem(_ =>
            {
                List<BookingInfo> l = null;
                string err = null, board = null;
                try
                {
                    // your bookings under this name and any name the character had before
                    List<TibiaLoot.Reservation> found = new List<TibiaLoot.Reservation>();
                    foreach (string nm in names)
                    {
                        string html = TibiaLoot.Get(TibiaLoot.BoardUrl(server, nm));
                        string bn = TibiaLoot.ServerName(html);
                        if (bn == null) { if (nm == owners[0]) throw new Exception("the page looked different"); continue; }
                        if (board == null) board = bn;
                        found.AddRange(TibiaLoot.Parse(html));
                    }
                    l = new List<BookingInfo>();
                    DateTime now = DateTime.Now;
                    foreach (TibiaLoot.Reservation r in found)
                    {
                        if (r.End <= now || !TibiaLoot.IsMine(r.Who, names)) continue;
                        BookingInfo b = new BookingInfo();
                        b.Spawn = r.Spawn; b.Who = r.Who; b.Start = r.Start; b.End = r.End; b.Slug = r.Slug;
                        foreach (string o in owners)
                            if (TibiaLoot.IsMine(r.Who, namesOf[o]))
                            {
                                if (!string.Equals(o, ch, StringComparison.OrdinalIgnoreCase)) b.Owner = o;   // shown on the card
                                break;
                            }
                        if (wantPic) b.Creatures = HuntPlaces.Creatures(r.Spawn, huntsFile);
                        System.Text.RegularExpressions.Match id = System.Text.RegularExpressions.Regex.Match(r.Img, "/spot-images/(\\d+)");
                        if (id.Success)
                        {
                            string mine = Path.Combine(spotDir, id.Groups[1].Value + ".png");
                            string theirs = bestiarySpots != null ? Path.Combine(bestiarySpots, id.Groups[1].Value + ".png") : null;
                            if (File.Exists(mine)) b.ImageFile = mine;
                            else if (theirs != null && File.Exists(theirs)) b.ImageFile = theirs;
                            else
                            {
                                try
                                {
                                    byte[] png = TibiaLoot.GetBytes("https://tibialoot.com" + r.Img);
                                    Directory.CreateDirectory(spotDir);
                                    File.WriteAllBytes(mine, png);
                                    b.ImageFile = mine;
                                }
                                catch { }
                            }
                        }
                        bool dup = false;
                        foreach (BookingInfo o in l) if (o.Spawn == b.Spawn && o.Start == b.Start) dup = true;
                        if (!dup) l.Add(b);
                    }
                    l.Sort((x, y) => x.Start.CompareTo(y.Start));
                }
                catch (Exception ex) { err = ex.Message; l = null; }

                // show the bookings right away; who's before / after, exp and pictures are filled in afterwards
                // (those can take a while and must never hold back a new or changed booking)
                Action publish = () =>
                {
                    if (bookingsChar != ownersKey) return; // switched character meanwhile
                    if (l != null)
                    {
                        foreach (BookingInfo nb in l)
                            foreach (BookingInfo ob in bookings)
                                if (ob.Key == nb.Key && ob != nb)
                                {
                                    if (nb.Prev == null) nb.Prev = ob.Prev;
                                    if (nb.Next == null) nb.Next = ob.Next;
                                    if (nb.Exp < 0 && wantExp && ob.ExpDays == DaysText(expDays)) { nb.Exp = ob.Exp; nb.ExpH = ob.ExpH; nb.ExpDays = ob.ExpDays; }
                                }
                        bookings = l;
                        if (board != null) bookingsBoardName = board;
                        bookingsStatus = string.Join(" + ", owners.ToArray()) + ": " + (l.Count == 0 ? "no bookings coming up" : l.Count + " booking" + (l.Count == 1 ? "" : "s") + " coming up") +
                                         "   (checked " + DateTime.Now.ToString("HH:mm") + ")";
                    }
                    else bookingsStatus = "Couldn't read TibiaLoot (" + err + ") - trying again in a minute";
                };
                try { invoker.Invoke((Action)(() => { publish(); bookingsReading = false; })); }
                catch { bookingsReading = false; }

                if (l == null || l.Count == 0 || bookingsExtrasBusy) return;
                bookingsExtrasBusy = true;
                try
                {
                    if (wantNeighbors) { try { FillNeighbors(l, server, names); } catch { } }
                    if (wantPic) { try { FetchCreaturePics(l); } catch { } }
                    if (wantExp)
                        foreach (string o in owners)
                        {
                            string own = o;
                            List<BookingInfo> part = l.FindAll(x => string.Equals(x.Owner.Length > 0 ? x.Owner : ch, own, StringComparison.OrdinalIgnoreCase));
                            if (part.Count > 0) { try { FillExp(part, server, namesOf[own], expDays); } catch { } }
                        }
                }
                finally { bookingsExtrasBusy = false; }
            });
        }

        volatile bool bookingsExtrasBusy;

        // ---- your exp in the booked spawn (TibiaLoot's stats page of that spawn, read at most every 10 minutes) ----
        // all your reservations TibiaLoot knows (read once, then only the last few days again every 10 minutes)
        readonly Dictionary<string, Dictionary<string, TibiaLoot.Hunt>> huntsDone = new Dictionary<string, Dictionary<string, TibiaLoot.Hunt>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, List<TibiaLoot.Hunt>> huntsRecent = new Dictionary<string, List<TibiaLoot.Hunt>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, DateTime> huntsCut = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, DateTime> huntsAt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        readonly object huntsGate = new object();

        static bool SameSpawn(TibiaLoot.Hunt h, BookingInfo b)
        {
            if (h.Slug.Length > 0 && b.Slug.Length > 0) return h.Slug == b.Slug;
            return string.Equals(h.Spawn, b.Spawn, StringComparison.OrdinalIgnoreCase);
        }

        static string DaysText(string d)
        {
            return d == "7d" ? "7 days" : d == "90d" ? "3 months" : d == "365d" ? "1 year" : d == "all" ? "all time" : "30 days";
        }

        void FillExp(List<BookingInfo> mine, string server, List<string> names, string days)
        {
            List<TibiaLoot.Hunt> hunts = new List<TibiaLoot.Hunt>();
            HashSet<string> seen = new HashSet<string>();
            foreach (string nm in names)
                foreach (TibiaLoot.Hunt h in HuntsOf(nm))
                    if (seen.Add(h.Key)) hunts.Add(h);
            DateTime since = days == "7d" ? DateTime.Now.AddDays(-7) : days == "90d" ? DateTime.Now.AddDays(-90) : days == "365d" ? DateTime.Now.AddDays(-365) :
                             days == "all" ? DateTime.MinValue : DateTime.Now.AddDays(-30);
            foreach (BookingInfo b in mine)
            {
                long sum = 0;
                foreach (TibiaLoot.Hunt h in hunts)
                    if (h.Exp > 0 && h.Start >= since && SameSpawn(h, b)) sum += h.Exp;
                b.Exp = sum; b.ExpH = -1; b.ExpDays = DaysText(days);
            }
        }

        // all reservations TibiaLoot knows for one name
        List<TibiaLoot.Hunt> HuntsOf(string ch)
        {
            List<TibiaLoot.Hunt> hunts = new List<TibiaLoot.Hunt>();
            lock (huntsGate)
            {
                DateTime today = TibiaLoot.BerlinToday, cut = today.AddDays(-2);
                DateTime at;
                bool fresh = huntsAt.TryGetValue(ch, out at) && (DateTime.UtcNow - at).TotalMinutes < 10;
                if (!fresh)
                {
                    try
                    {
                        Dictionary<string, TibiaLoot.Hunt> done;
                        DateTime from;
                        if (!huntsDone.TryGetValue(ch, out done)) { done = new Dictionary<string, TibiaLoot.Hunt>(); from = new DateTime(2025, 1, 1); }
                        else from = huntsCut[ch];
                        List<TibiaLoot.Hunt> recent = new List<TibiaLoot.Hunt>();
                        foreach (TibiaLoot.Hunt h in TibiaLoot.Hunts(ch, from, today))
                        {
                            if (h.Start.Date < cut && h.Exp >= 0) done[h.Key] = h;   // over long ago: won't change any more
                            else recent.Add(h);
                        }
                        huntsDone[ch] = done;
                        huntsRecent[ch] = recent;
                        huntsCut[ch] = cut;
                        huntsAt[ch] = DateTime.UtcNow;
                    }
                    catch { huntsAt[ch] = DateTime.UtcNow; }   // e.g. TibiaLoot doesn't know this name (yet): ask again in 10 minutes
                }
                Dictionary<string, TibiaLoot.Hunt> d0;
                if (huntsDone.TryGetValue(ch, out d0)) hunts.AddRange(d0.Values);
                List<TibiaLoot.Hunt> r0;
                if (huntsRecent.TryGetValue(ch, out r0)) foreach (TibiaLoot.Hunt h in r0) if (d0 == null || !d0.ContainsKey(h.Key)) hunts.Add(h);
            }
            return hunts;
        }

        // ---- creature pictures (TibiaWiki, downloaded once into the icons folder) ----
        readonly Dictionary<string, Bitmap> creaturePics = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);

        void FetchCreaturePics(List<BookingInfo> mine)
        {
            foreach (BookingInfo b in mine)
                foreach (string c in b.Creatures)
                {
                    if (Wiki.KnownMissing(c)) continue;
                    if (File.Exists(Path.Combine(IconStore.Folder, Wiki.WikiFileFor(c)))) continue;
                    using (Bitmap bi = Wiki.BuiltIn(c)) if (bi != null) continue;
                    if (!Wiki.SavePicture(c, c)) Wiki.MarkMissing(c);
                    else lock (creaturePics) creaturePics.Remove(c);
                }
        }

        Bitmap CreaturePic(string name)
        {
            Bitmap b;
            lock (creaturePics)
                if (creaturePics.TryGetValue(name, out b)) return b;   // null = no picture (yet)
            if (name.StartsWith("http://") || name.StartsWith("https://")) return null;   // still downloading
            // loaded outside the lock: other pictures (and the screen updates) never wait for this one
            if (IsPictureFile(name))
            {
                try { using (FileStream fs = new FileStream(name, FileMode.Open, FileAccess.Read, FileShare.ReadWrite)) using (Image im = Image.FromStream(fs)) b = Wiki.Fullest(im); if (b != null) { Nameplate.Strip(b); b = Trim(b); } }   // empty border cut off, like wiki pictures
                catch { b = null; }
            }
            else
            {
                b = Wiki.CachedImage(name);
                if (b != null) { Nameplate.Strip(b); b = Trim(b); }
            }
            lock (creaturePics)
            {
                Bitmap had;
                if (creaturePics.TryGetValue(name, out had)) { if (b != null && b != had) b.Dispose(); return had; }
                creaturePics[name] = b;
            }
            return b;
        }


        // cut the empty border around a creature so it fills its little square
        static Bitmap Trim(Bitmap b)
        {
            int x0 = b.Width, y0 = b.Height, x1 = -1, y1 = -1;
            for (int y = 0; y < b.Height; y++)
                for (int x = 0; x < b.Width; x++)
                    if (b.GetPixel(x, y).A > 20) { if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; }
            if (x1 < 0) return b;
            Bitmap c = b.Clone(new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), b.PixelFormat);
            b.Dispose();
            return c;
        }

        // ---- who has your spawns before / after you ----
        // reservations seen on the boards (TibiaLoot only lists upcoming ones, so earlier ones are remembered here)
        readonly List<TibiaLoot.Reservation> seenRes = new List<TibiaLoot.Reservation>();

        void FillNeighbors(List<BookingInfo> mine, string server, List<string> ch)
        {
            List<TibiaLoot.Reservation> all = new List<TibiaLoot.Reservation>();
            HashSet<string> spawns = new HashSet<string>();
            foreach (BookingInfo b in mine) spawns.Add(b.Spawn);
            foreach (string sp in spawns)
            {
                try
                {
                    foreach (TibiaLoot.Reservation r in TibiaLoot.Parse(TibiaLoot.Get(TibiaLoot.BoardUrl(server, sp))))
                        if (string.Equals(r.Spawn, sp, StringComparison.OrdinalIgnoreCase)) all.Add(r);
                }
                catch { }
            }
            // add what Tibia Bestiary saw (it keeps the last 2 days) and what we saw earlier
            try
            {
                string f = BookingsPath();
                if (f != null)
                    foreach (BookingInfo o in BestiaryBookings.ReadAll(f))
                        if (spawns.Contains(o.Spawn)) { TibiaLoot.Reservation r = new TibiaLoot.Reservation(); r.Spawn = o.Spawn; r.Who = o.Who; r.Start = o.Start; r.End = o.End; all.Add(r); }
            }
            catch { }
            lock (seenRes)
            {
                DateTime cut = DateTime.Now.AddDays(-2);
                seenRes.RemoveAll(r => r.End < cut);
                foreach (TibiaLoot.Reservation r in all)
                    if (!seenRes.Exists(x => x.Spawn == r.Spawn && x.Start == r.Start)) seenRes.Add(r);
                all = new List<TibiaLoot.Reservation>(seenRes);
            }
            foreach (BookingInfo b in mine)
            {
                TibiaLoot.Reservation prev = null, next = null;
                foreach (TibiaLoot.Reservation r in all)
                {
                    if (!string.Equals(r.Spawn, b.Spawn, StringComparison.OrdinalIgnoreCase) || TibiaLoot.IsMine(r.Who, ch)) continue;
                    if (r.End <= b.Start.AddMinutes(1) && (prev == null || r.End > prev.End)) prev = r;
                    if (r.Start >= b.End.AddMinutes(-1) && (next == null || r.Start < next.Start)) next = r;
                }
                if (prev != null) { b.Prev = new Neighbor(); b.Prev.Who = prev.Who; b.Prev.Start = prev.Start; b.Prev.End = prev.End; }
                if (next != null) { b.Next = new Neighbor(); b.Next.Who = next.Who; b.Next.Start = next.Start; b.Next.End = next.End; }
                // vocation / level of the names
                foreach (Neighbor n in new Neighbor[] { b.Prev, b.Next })
                    if (n != null)
                        foreach (string nm in n.Who.Split('/'))
                            if (nm.Trim().Length > 0 && !Presence.Known(nm)) Presence.Lookup(nm.Trim());
            }
        }

        // the world's online list, once a minute while before/after is shown
        DateTime presenceAt = DateTime.MinValue;
        volatile bool presenceBusy;

        void PollPresence()
        {
            if (presenceBusy || (DateTime.UtcNow - presenceAt).TotalSeconds < 60) return;
            presenceAt = DateTime.UtcNow;
            presenceBusy = true;
            string ch = playingChar;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    if (string.IsNullOrEmpty(Presence.SeenFile))
                    {
                        Presence.SeenFile = Path.Combine(Settings.Dir, "online_seen.json");
                        string bf = null;
                        try { string f = BookingsPath(); if (f != null) bf = Path.Combine(Path.GetDirectoryName(f), "online_seen.json"); } catch { }
                        Presence.Load(bf);
                    }
                    string world = Presence.World;
                    if (string.IsNullOrEmpty(world) && !string.IsNullOrEmpty(ch))
                    {
                        string[] me = Presence.Lookup(ch);
                        if (me != null && me.Length > 2 && me[2].Length > 0) world = me[2];
                    }
                    if (string.IsNullOrEmpty(world)) world = "Celesta";
                    Presence.Poll(world);
                    Presence.Save();
                }
                catch { }
                presenceBusy = false;
            });
        }

        // ---- alerts: booking starts / ends soon / ended ----
        readonly HashSet<string> alerted = new HashSet<string>();

        void BookingAlerts(DateTime now)
        {
            foreach (BookingInfo b in bookings)
            {
                string k = b.Key;
                if (now >= b.Start && now < b.Start.AddMinutes(2) && alerted.Add(k + "|start")) Alert(b, settings.BookStartSound, now);
                if (settings.BookWarnMin > 0 && now >= b.End.AddMinutes(-settings.BookWarnMin) && now < b.End && b.End.AddMinutes(-settings.BookWarnMin) > b.Start && alerted.Add(k + "|warn"))
                    Alert(b, settings.BookWarnSound, now);
                if (now >= b.End && now < b.End.AddMinutes(2) && alerted.Add(k + "|end")) Alert(b, settings.BookEndSound, now);
            }
        }

        // the person before / after you logged in or out
        readonly Dictionary<string, bool> peerOnline = new Dictionary<string, bool>();

        void PeerAlerts(List<BookingInfo> live, DateTime now)
        {
            bool flash = settings.BookPeerFlash, sound = !string.IsNullOrEmpty(settings.BookPeerSound) && settings.BookPeerSound != "none";
            foreach (BookingInfo b in live)
                foreach (Neighbor n in new Neighbor[] { settings.BookPrev ? b.Prev : null, settings.BookNext ? b.Next : null })
                {
                    if (n == null) continue;
                    foreach (string nm0 in n.Who.Split('/'))
                    {
                        string nm = nm0.Trim().ToLowerInvariant();
                        if (nm.Length == 0) continue;
                        bool? on = Presence.IsOnline(nm);
                        if (on == null) continue;
                        bool was;
                        if (peerOnline.TryGetValue(nm, out was) && was != on.Value && (flash || sound))
                        {
                            if (sound && settings.Sound) Sounds.Play(settings.BookPeerSound, settings.Volume);
                            if (flash && bookWin != null) bookWin.FlashUntil[b.Key] = now.AddSeconds(4);
                        }
                        peerOnline[nm] = on.Value;
                    }
                }
        }

        void Alert(BookingInfo b, string sound, DateTime now)
        {
            if (settings.Sound && !string.IsNullOrEmpty(sound) && sound != "none") Sounds.Play(sound, settings.Volume);
            if (settings.BookFlash && bookWin != null) bookWin.FlashUntil[b.Key] = now.AddSeconds(6);
        }

        public void ResetBookSize()
        {
            if (bookWin != null && !bookWin.IsDisposed) { bookWin.Scale = settings.BookScale; bookWin.Version++; bookWin.Invalidate(); }
        }

        DateTime bookUpdAt = DateTime.MinValue;
        bool bookLastShow, bookLastGrab;

        void UpdateBookings(Rectangle client, bool show, bool grab)
        {
            if (!settings.BookingsOn)
            {
                if (bookWin != null && !bookWin.IsDisposed && bookWin.Visible) bookWin.Hide();
                return;
            }
            // 5 times a second is plenty (right away when Tibia gets / loses focus or Ctrl / Alt is pressed)
            if ((DateTime.UtcNow - bookUpdAt).TotalMilliseconds < 200 && show == bookLastShow && grab == bookLastGrab) return;
            bookUpdAt = DateTime.UtcNow;
            bookLastShow = show;
            bookLastGrab = grab;
            RefreshBookings(false);
            DateTime now = DateTime.Now;
            if (settings.BookPrev || settings.BookNext || quickBoxes.Exists(q => q.Item.Kind == "spawn")) PollPresence();
            BookingsWindow.CountdownOn = settings.BookCountdown;
            BookingAlerts(now);
            List<BookingInfo> live = bookings.FindAll(b => b.End > now ||
                (bookWin != null && bookWin.FlashUntil.ContainsKey(b.Key) && bookWin.FlashUntil[b.Key] > now)); // stays while it blinks at the end
            if (live.Count > 5) live = live.GetRange(0, 5);
            if (bookWin == null || bookWin.IsDisposed)
            {
                bookWin = new BookingsWindow();
                bookWin.Scale = settings.BookScale;
                bookWin.Resized = sc => { settings.BookScale = sc; settings.Save(); };
                bookWin.Dropped = p =>
                {
                    Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
                    if (c.IsEmpty) return;
                    Rectangle card = new Rectangle(p, bookWin.Size);
                    settings.BookAnchor = AnchorFor(c, card);
                    Point k = CornerOf(c, card, settings.BookAnchor);
                    settings.BookX = k.X; settings.BookY = k.Y;
                    settings.Save();
                };
            }
            PeerAlerts(live, now);
            bookWin.Items = live;
            bookWin.ShowPrev = settings.BookPrev;
            bookWin.ShowNext = settings.BookNext;
            bookWin.ShowPic = settings.BookPic;
            bookWin.PrevOfflineOnly = settings.BookPrevOffline;
            bookWin.NextOnlineOnly = settings.BookNextOnline;
            bookWin.PrevMin = settings.BookPrevTimed ? settings.BookPrevMin : 0;
            bookWin.NextMin = settings.BookNextTimed ? settings.BookNextMin : 0;
            bookWin.PrevLastMin = settings.BookPrevLastTimed ? settings.BookPrevLastMin : 0;
            bookWin.NextLastMin = settings.BookNextLastTimed ? settings.BookNextLastMin : 0;
            bookWin.ShowExp = settings.BookExp;
            bookWin.PrevGapMin = settings.BookPrevGapOn ? settings.BookPrevGapMin : 0;
            bookWin.NextGapMin = settings.BookNextGapOn ? settings.BookNextGapMin : 0;
            bookWin.ShowFreeAfter = settings.BookFreeAfter;
            if (bookWin.CreaturePic == null) bookWin.CreaturePic = CreaturePic;
            if (!bookWin.Busy) bookWin.SetClickThrough(!grab);
            bookWin.ApplyOpacity(settings.BookOpacity > 0 ? settings.BookOpacity : Look.Opacity);
            if (settings.BookAnchor == "" && !client.IsEmpty && bookWin.Width > 10)
            {
                // older save: top-left corner - work out the corner to keep from where it is now
                Rectangle card = new Rectangle(client.X + settings.BookX, client.Y + settings.BookY, bookWin.Width, bookWin.Height);
                settings.BookAnchor = AnchorFor(client, card);
                Point k = CornerOf(client, card, settings.BookAnchor);
                settings.BookX = k.X; settings.BookY = k.Y;
                settings.Save();
            }
            string ba = settings.BookAnchor == "" ? "tl" : settings.BookAnchor;
            Point bk = new Point(settings.BookX, settings.BookY);
            bookWin.Place(sz => TopLeft(client, bk, ba, sz), show && !client.IsEmpty && !settings.BookHidden);
        }

        // ---- cards grow away from the corner nearest to where you put them ----
        // (bottom-left: it grows up, top-right: down and to the left, ...)
        static string AnchorFor(Rectangle client, Rectangle card)
        {
            int cx = card.X + card.Width / 2, cy = card.Y + card.Height / 2;
            return (cy > client.Y + client.Height / 2 ? "b" : "t") + (cx > client.X + client.Width / 2 ? "r" : "l");
        }

        // the remembered corner (relative to Tibia's window) for a card dropped at 'card'
        static Point CornerOf(Rectangle client, Rectangle card, string anchor)
        {
            return new Point((anchor.EndsWith("r") ? card.Right : card.Left) - client.X, (anchor.StartsWith("b") ? card.Bottom : card.Top) - client.Y);
        }

        static Point TopLeft(Rectangle client, Point corner, string anchor, Size size)
        {
            int x = client.X + corner.X, y = client.Y + corner.Y;
            if (anchor.EndsWith("r")) x -= size.Width;
            if (anchor.StartsWith("b")) y -= size.Height;
            return new Point(x, y);
        }

        // ================= now playing (Spotify, via Windows' media controls) =================
        MusicWindow musicWin;
        NowPlaying.Info song;
        volatile bool musicReading;
        DateTime musicReadAt = DateTime.MinValue, musicUpdAt = DateTime.MinValue;
        public string MusicStatus = "";

        void ReadMusic()
        {
            if (musicReading || (DateTime.UtcNow - musicReadAt).TotalMilliseconds < 1500) return;
            musicReadAt = DateTime.UtcNow;
            musicReading = true;
            bool onlySpotify = settings.MusicOnlySpotify;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                NowPlaying.Info i = null;
                string err = "";
                try { i = ReadNow(onlySpotify); err = NowPlaying.LastError; }
                catch (Exception ex) { err = ex.GetType().Name + ": " + ex.Message; }   // e.g. Windows too old for media controls
                try
                {
                    invoker.BeginInvoke((Action)(() =>
                    {
                        song = i;
                        MusicStatus = i != null ? (i.Playing ? "Playing: " : "Paused: ") + i.Title + " \u2013 " + i.Artist
                                    : err.Length > 0 ? "Can't read the media controls (" + err + ")"
                                    : onlySpotify ? "Spotify isn't playing anything (or isn't open)" : "Nothing is playing";
                        musicReading = false;
                    }));
                }
                catch { musicReading = false; }
            });
        }

        // own method, so a Windows without media controls only fails here (caught above)
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        static NowPlaying.Info ReadNow(bool onlySpotify) { return NowPlaying.Read(onlySpotify); }

        void UpdateMusic(Rectangle client, bool show, bool grab)
        {
            if (!settings.MusicOn)
            {
                if (musicWin != null && !musicWin.IsDisposed && musicWin.Visible) musicWin.Hide();
                song = null;
                return;
            }
            if ((DateTime.UtcNow - musicUpdAt).TotalMilliseconds < 200 && !grab) return;
            musicUpdAt = DateTime.UtcNow;
            ReadMusic();
            if (musicWin == null || musicWin.IsDisposed)
            {
                musicWin = new MusicWindow();
                musicWin.Scale = settings.MusicScale;
                musicWin.Resized = sc => { settings.MusicScale = sc; settings.Save(); };
                musicWin.Dropped = p =>
                {
                    Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
                    if (c.IsEmpty) return;
                    Rectangle card = new Rectangle(p, musicWin.Size);
                    settings.MusicAnchor = AnchorFor(c, card);
                    Point k = CornerOf(c, card, settings.MusicAnchor);
                    settings.MusicX = k.X; settings.MusicY = k.Y;
                    settings.Save();
                };
            }
            NowPlaying.Info i = song;
            if (i != null && !i.Playing && settings.MusicHidePaused) i = null;
            musicWin.Song = i;
            musicWin.ShowElapsed = settings.MusicElapsed;
            musicWin.ShowLeft = settings.MusicLeft;
            musicWin.ShowLength = settings.MusicLength;
            musicWin.ShowBar = settings.MusicBar;
            musicWin.CoverMode = settings.MusicCover;
            if (!musicWin.Busy) musicWin.SetClickThrough(!grab);
            musicWin.ApplyOpacity(settings.MusicOpacity > 0 ? settings.MusicOpacity : Look.Opacity);
            string ma = settings.MusicAnchor == "" ? "tl" : settings.MusicAnchor;
            Point mk = new Point(settings.MusicX, settings.MusicY);
            musicWin.Place(sz => TopLeft(client, mk, ma, sz), show && !client.IsEmpty);
        }

        public void ResetMusicSize()
        {
            if (musicWin != null && !musicWin.IsDisposed) { musicWin.Scale = settings.MusicScale; musicWin.Version++; musicWin.Invalidate(); }
        }

        // ================= quick timers (Ctrl + Alt + R) =================
        readonly List<QuickBox> quickBoxes = new List<QuickBox>();
        readonly Dictionary<QuickBox, Point> quickPos = new Dictionary<QuickBox, Point>();   // the box's kept corner, relative to Tibia's window
        readonly Dictionary<QuickBox, string> quickAnchor = new Dictionary<QuickBox, string>();
        QuickWindow quickWin;
        bool quickKeyWas, spawnKeyWas, spawnToggleWas, ownToggleWas, markKeyWas;
        int outlinesLook;
        SpawnSearch spawnWin;

        [DllImport("user32.dll", EntryPoint = "SetWindowPos")] static extern bool SetWindowPosApp(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] static extern uint GetWindowPidApp(IntPtr h, out uint pid);
        [DllImport("user32.dll", EntryPoint = "GetWindowLong")] static extern int GetWindowLongApp(IntPtr h, int idx);
        [DllImport("user32.dll", EntryPoint = "GetWindow")] static extern IntPtr GetWindowApp(IntPtr h, uint cmd);
        static readonly uint ownPid = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        readonly List<IntPtr> ownRaised = new List<IntPtr>();

        // one of our real windows (settings, spawn search, quick timer, a message ...) in front: it goes above
        // the cards / boxes / pictures; when you leave it, it's a normal window again
        void KeepOwnWindowOnTop()
        {
            IntPtr fg = TibiaWindow.Foreground;
            bool own = false;
            if (fg != IntPtr.Zero)
            {
                uint pid; GetWindowPidApp(fg, out pid);
                own = pid == ownPid && (GetWindowLongApp(fg, -20) & 0x08000000) == 0;   // not one of the overlays (they never take the focus)
            }
            ArrangeBelow(own);
            // Tibia just came to the front: all overlays (timers, REC badge, music ...) straight back on top of it
            if (fg != lastFgSeen)
            {
                lastFgSeen = fg;
                if (fg != IntPtr.Zero && fg == tibiaHwnd)
                    foreach (Form o in OverlayForms())
                        if (o != null && !o.IsDisposed && o.Visible) SetWindowPosApp(o.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
            bool hold = own || belowMode;   // our window in front, or another program in front of Tibia: nothing pushes itself up
            OwnFront.On = hold; MusicWindow.HoldTop = hold; StatusBadge.HoldTop = hold; BookingsWindow.HoldTop = hold;
            if (!own || ownRaised.Count == 0 || ownRaised[ownRaised.Count - 1] != fg)
            {
                HashSet<IntPtr> overlays = new HashSet<IntPtr>();
                foreach (Form o in OverlayForms()) if (o != null && !o.IsDisposed && o.IsHandleCreated) overlays.Add(o.Handle);
                foreach (IntPtr h in ownRaised)
                {
                    if (overlays.Contains(h)) continue;   // an overlay (e.g. the REC badge you dragged) stays on top
                    SetWindowPosApp(h, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // not topmost any more
                    // NOTOPMOST alone leaves it above every normal window - also above Tibia you just clicked into,
                    // where the overlays then cover it. Put it right behind the window now in front.
                    if (!own && fg != IntPtr.Zero && (GetWindowLongApp(fg, -20) & 0x8) == 0)
                        SetWindowPosApp(h, fg, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
                }
                ownRaised.Clear();
                ownRaisedAt = DateTime.MinValue;
                if (!own) return;
                // the window and the windows it belongs to (a message box over the settings window ...), the owner first
                for (IntPtr h = fg; h != IntPtr.Zero && ownRaised.Count < 6; h = GetWindowApp(h, 4))
                    if ((GetWindowLongApp(h, -20) & 0x8) == 0) ownRaised.Insert(0, h);   // already topmost by itself: leave it alone
                if (ownRaised.Count == 0 || ownRaised[ownRaised.Count - 1] != fg) ownRaised.Add(fg);
            }
            // once a second is enough (the cards don't push themselves up meanwhile)
            if ((DateTime.UtcNow - ownRaisedAt).TotalMilliseconds < 250) return;
            ownRaisedAt = DateTime.UtcNow;
            foreach (IntPtr h in ownRaised) SetWindowPosApp(h, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
        }
        DateTime ownRaisedAt = DateTime.MinValue;
        IntPtr lastFgSeen = IntPtr.Zero;

        [DllImport("user32.dll", EntryPoint = "GetWindowRect")] static extern bool GetWindowRectApp(IntPtr h, out RECTA r);
        [StructLayout(LayoutKind.Sequential)] struct RECTA { public int L, T, R, B; }

        // "show when Tibia isn't the active window" means: while you can still see Tibia (e.g. on another screen).
        // Another program in front covering Tibia -> nothing of ours floats over that program.
        bool TibiaCovered(Rectangle client)
        {
            IntPtr fg = TibiaWindow.Foreground;
            if (fg == IntPtr.Zero || fg == tibiaHwnd) return false;
            uint pid; GetWindowPidApp(fg, out pid);
            if (pid == ownPid) return false;                       // our own settings window etc.
            RECTA r;
            if (!GetWindowRectApp(fg, out r)) return false;
            Rectangle w = Rectangle.FromLTRB(r.L, r.T, r.R, r.B);
            if (w.Width <= 0 || w.Height <= 0) return false;
            Rectangle x = Rectangle.Intersect(w, client);
            return (long)x.Width * x.Height > (long)client.Width * client.Height / 4;   // covers a good part of Tibia
        }

        // ---- while another program is in front (and "show while Tibia isn't active" is on): everything of ours
        //      sits right on top of Tibia - not on top of that program ----
        bool belowMode;
        DateTime belowAt = DateTime.MinValue;
        bool lastShow, lastTibiaFg;

        List<Form> OverlayForms()
        {
            List<Form> l = new List<Form>();
            foreach (TimerWindow tw in AllWindows()) l.Add(tw);
            if (bookWin != null) l.Add(bookWin);
            if (musicWin != null) l.Add(musicWin);
            if (badge != null) l.Add(badge);
            l.AddRange(quickBoxes.ToArray());
            l.AddRange(PictureWindows());
            if (outlines != null) l.Add(outlines);   // last: lies closest to Tibia, under the rest
            return l.FindAll(f => f != null && !f.IsDisposed && f.IsHandleCreated && f.Visible);
        }

        IntPtr lastOtherFg = IntPtr.Zero;   // the last window in front that isn't ours

        void ArrangeBelow(bool ownFront)
        {
            IntPtr fg = TibiaWindow.Foreground;
            if (!ownFront && fg != IntPtr.Zero) lastOtherFg = fg;
            // our tray menu / settings in front: it counts as Tibia only if Tibia was in front before it
            bool tibiaContext = lastTibiaFg || (ownFront && lastOtherFg == tibiaHwnd);
            bool want = lastShow && !tibiaContext && tibiaHwnd != IntPtr.Zero && TibiaWindow.IsTibia(tibiaHwnd);
            if (want != belowMode)
            {
                belowMode = want;
                belowAt = DateTime.MinValue;
                if (!want)
                {
                    // Tibia (or nothing of note) in front again: back on top
                    if (outlines != null && !outlines.IsDisposed && outlines.Visible && outlines.IsHandleCreated)
                        SetWindowPosApp(outlines.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
                    RaiseAboveOutlines();
                    return;
                }
            }
            if (!belowMode || (DateTime.UtcNow - belowAt).TotalMilliseconds < 400) return;
            belowAt = DateTime.UtcNow;
            foreach (Form f in OverlayForms())
            {
                IntPtr h = f.Handle;
                if ((GetWindowLongApp(h, -20) & 0x8) != 0)
                    SetWindowPosApp(h, new IntPtr(-2), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);   // not topmost
                if (RightAboveTibia(h)) continue;   // already in place: nothing to do
                IntPtr above = GetWindowApp(tibiaHwnd, 3);   // the window right above Tibia
                if (above == h) continue;
                IntPtr after = above == IntPtr.Zero || (GetWindowLongApp(above, -20) & 0x8) != 0 ? IntPtr.Zero : above;   // HWND_TOP if Tibia is the top normal window
                SetWindowPosApp(h, after, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            }
        }

        // only our own windows between it and Tibia?
        bool RightAboveTibia(IntPtr h)
        {
            IntPtr w = h;
            for (int i = 0; i < 80; i++)
            {
                w = GetWindowApp(w, 2);   // next one down
                if (w == IntPtr.Zero) return false;
                if (w == tibiaHwnd) return true;
                uint pid; GetWindowPidApp(w, out pid);
                if (pid != ownPid) return false;
            }
            return false;
        }

        // the slot frames lie under everything else of ours (timer boxes, booking / music cards, quick boxes, badge)
        void RaiseAboveOutlines()
        {
            List<Form> l = new List<Form>();
            foreach (TimerWindow tw in AllWindows()) l.Add(tw);
            if (bookWin != null) l.Add(bookWin);
            if (musicWin != null) l.Add(musicWin);
            if (badge != null) l.Add(badge);
            l.AddRange(quickBoxes.ToArray());
            l.AddRange(PictureWindows());
            foreach (Form f in l)
                if (f != null && !f.IsDisposed && f.Visible && f.IsHandleCreated)
                    SetWindowPosApp(f.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010);
            ownRaisedAt = DateTime.MinValue;   // our window in front goes back above them right away
        }

        // a window opens where (and as big as) it was last time - if that's still on a screen
        public void Remember(Form f, string key, bool size)
        {
            Rectangle r;
            if (settings.WinBounds.TryGetValue(key, out r))
            {
                bool on = false;
                foreach (Screen sc in Screen.AllScreens) if (sc.WorkingArea.IntersectsWith(new Rectangle(r.X, r.Y, Math.Max(100, r.Width), 40))) on = true;
                if (on)
                {
                    f.StartPosition = FormStartPosition.Manual;
                    if (size && r.Width >= f.MinimumSize.Width && r.Height >= f.MinimumSize.Height) f.Bounds = r;
                    else f.Location = r.Location;
                }
            }
            f.FormClosing += (s, e) =>
            {
                Rectangle b = f.WindowState == FormWindowState.Normal ? f.Bounds : f.RestoreBounds;
                settings.WinBounds[key] = b;
                settings.Save();
            };
        }

        public void OpenSpawnSearch()
        {
            if (spawnWin != null && !spawnWin.IsDisposed) { spawnWin.Bring(); return; }
            SpawnSearch.LastPos = settings.SpawnWinX != int.MinValue ? new Point(settings.SpawnWinX, settings.SpawnWinY) : (Point?)null;
            spawnWin = new SpawnSearch();
            if (settings.WinBounds.ContainsKey("spawns")) SpawnSearch.LastPos = null;
            Remember(spawnWin, "spawns", true);
            spawnWin.Server = LootServer;
            spawnWin.Pin = PinSpawn;
            SpawnSearch sw = spawnWin;
            sw.FormClosing += (s, e) => { settings.SpawnWinX = sw.Left; settings.SpawnWinY = sw.Top; settings.Save(); };
            sw.Show();
            sw.Activate();
        }

        void PinSpawn(string spawn, List<TibiaLoot.Reservation> found)
        {
            foreach (QuickBox o in quickBoxes) if (o.Item.Kind == "spawn" && o.Item.Spawn == spawn) return;   // already there
            QuickItem it = new QuickItem();
            it.Kind = "spawn"; it.Spawn = spawn; it.Title = spawn; it.Start = DateTime.Now;
            it.Bookings = found; it.CheckedAt = DateTime.Now.AddSeconds(-59);   // names / levels looked up right away
            string hf = null;
            try { hf = BookingsPath(); } catch { }
            it.Pictures.AddRange(HuntPlaces.Creatures(spawn, hf));
            settings.SpawnHidden = false;
            AddQuick(it);
        }

        // spawn cards: TibiaLoot again every minute
        void RefreshSpawnCards()
        {
            string server = LootServer();
            if (string.IsNullOrEmpty(server)) return;
            foreach (QuickBox b in quickBoxes)
            {
                QuickItem it = b.Item;
                if (it.Kind != "spawn" || (DateTime.Now - it.CheckedAt).TotalSeconds < 60) continue;
                it.CheckedAt = DateTime.Now;
                string sp = it.Spawn;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        List<TibiaLoot.Reservation> l = TibiaLoot.Parse(TibiaLoot.Get(TibiaLoot.BoardUrl(server, sp))).FindAll(r => r.Spawn == sp);
                        invoker.BeginInvoke((Action)(() => it.Bookings = l));
                        // level + vocation of everyone on it (cached by Presence)
                        foreach (TibiaLoot.Reservation r in l)
                            foreach (string nm in r.Who.Split('/'))
                                if (nm.Trim().Length > 0 && !Presence.Known(nm.Trim())) Presence.Lookup(nm.Trim());
                    }
                    catch { }
                });
            }
        }

        public void OpenQuick()
        {
            if (quickWin != null && !quickWin.IsDisposed) { quickWin.Bring(); return; }
            // raid text on the clipboard: start right there
            string page = "timer", clip = "";
            try { if (Clipboard.ContainsText()) clip = Clipboard.GetText(); } catch { }
            if (clip.Length > 0 && clip.Length < 5000 && Raids.Find(clip, DateTime.Now) != null) page = "raid";
            QuickWindow.LastPos = settings.QuickWinX != int.MinValue ? new Point(settings.QuickWinX, settings.QuickWinY) : (Point?)null;
            quickWin = new QuickWindow(page);
            quickWin.Start = AddQuick;
            QuickWindow qw = quickWin;
            qw.FormClosing += (s, e) => { settings.QuickWinX = qw.Left; settings.QuickWinY = qw.Top; settings.Save(); };
            quickWin.Show();
            quickWin.Activate();
        }

        void AddQuick(QuickItem it)
        {
            QuickBox b = NewQuickBox(it);
            AddQuickBox(b, it);
        }

        QuickBox NewQuickBox(QuickItem it)
        {
            QuickBox b = new QuickBox();
            b.Item = it;
            b.Scale = settings.QuickScale;
            b.Picture = n => CreaturePic(n);
            b.Dropped = (qb, p) =>
            {
                Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
                if (c.IsEmpty) return;
                Rectangle card = new Rectangle(p, qb.Size);
                string an = AnchorFor(c, card);
                Point k = CornerOf(c, card, an);
                quickPos[qb] = k; quickAnchor[qb] = an;
                settings.QuickX = k.X; settings.QuickY = k.Y; settings.QuickAnchor = an;   // new ones go here
                settings.Save();
            };
            b.Resized = (qb, sc) => { settings.QuickScale = sc; settings.Save(); };
            b.Closing = qb => CloseQuick(qb);
            return b;
        }

        void AddQuickBox(QuickBox b, QuickItem it)
        {
            // the last place you put one; next to the others (away from the kept corner) if that's taken
            string an0 = settings.QuickAnchor == "" ? "tl" : settings.QuickAnchor;
            bool up = an0.StartsWith("b");
            Point at = new Point(settings.QuickX, settings.QuickY);
            int edge = int.MinValue;
            foreach (QuickBox o in quickBoxes)
            {
                Point op;
                if (!quickPos.TryGetValue(o, out op)) continue;
                if (Math.Abs(op.X - at.X) >= 40) continue;
                if (!up && op.Y >= at.Y - 5) edge = Math.Max(edge, op.Y + Math.Max(o.Height, 30) + 4);
                if (up && op.Y <= at.Y + 5) edge = Math.Max(edge, -(op.Y - Math.Max(o.Height, 30) - 4));
            }
            if (edge != int.MinValue) at = new Point(at.X, up ? -edge : edge);
            quickPos[b] = at;
            quickAnchor[b] = an0;
            quickBoxes.Add(b);
            if (settings.QuickPics && it.Pictures.Count > 0)
            {
                List<string> names = new List<string>(it.Pictures);
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    foreach (string n in names)
                    {
                        try
                        {
                            if (n.StartsWith("http://") || n.StartsWith("https://"))
                            {
                                string file = DownloadPicture(n);
                                if (file != null)
                                    invoker.BeginInvoke((Action)(() => { int i = it.Pictures.IndexOf(n); if (i >= 0) it.Pictures[i] = file; }));
                                continue;
                            }
                            if (IsPictureFile(n)) continue;
                            if (Wiki.KnownMissing(n)) continue;
                            if (File.Exists(Path.Combine(IconStore.Folder, Wiki.WikiFileFor(n)))) continue;
                            using (Bitmap bi = Wiki.BuiltIn(n)) if (bi != null) continue;
                            if (!Wiki.SavePicture(n, n)) Wiki.MarkMissing(n);
                            else lock (creaturePics) creaturePics.Remove(n);
                        }
                        catch { }
                    }
                });
            }
        }

        static bool IsPictureFile(string n)
        {
            try { return n.Length > 3 && Path.IsPathRooted(n) && File.Exists(n); } catch { return false; }
        }

        // a link: the picture itself, or a page (imgur & co) whose preview picture (og:image) is used
        static string DownloadPicture(string url)
        {
            try { return DownloadPicture0(url); }
            catch
            {
                // refused (403 on some PCs): Windows' own curl
                byte[] data = Wiki.CurlBytes(url);
                if (data == null || data.Length < 8) data = Wiki.ViaProxy(url);
                if (data == null || data.Length < 8) throw;
                string ext = data[0] == 'G' && data[1] == 'I' && data[2] == 'F' ? ".gif" : data[0] == 0x89 && data[1] == 'P' ? ".png" :
                             data[0] == 0xFF && data[1] == 0xD8 ? ".jpg" : data[0] == 'B' && data[1] == 'M' ? ".bmp" : null;
                if (ext == null) throw;
                using (MemoryStream check = new MemoryStream(data)) using (Image im = Image.FromStream(check)) { }   // really a picture?
                string dir = Path.Combine(IconStore.Folder, "quick");
                Directory.CreateDirectory(dir);
                string f = Path.Combine(dir, "link_" + ((uint)url.GetHashCode()).ToString("x8") + ext);
                File.WriteAllBytes(f, data);
                return f;
            }
        }

        static string DownloadPicture0(string url)
        {
            if (url.Contains("nocookie.net") && !url.Contains("format=original"))
                url += (url.Contains("?") ? "&" : "?") + "format=original";   // the wiki's server sends WebP otherwise
            for (int hop = 0; hop < 2; hop++)
            {
                System.Net.HttpWebRequest rq = (System.Net.HttpWebRequest)System.Net.WebRequest.Create(url);
                rq.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) TibiaTimers";
                rq.Timeout = 15000;
                rq.AllowAutoRedirect = true;
                using (System.Net.WebResponse rs = rq.GetResponse())
                using (Stream st = rs.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    st.CopyTo(ms);
                    byte[] data = ms.ToArray();
                    string type = (rs.ContentType ?? "").ToLowerInvariant();
                    if (type.StartsWith("image/"))
                    {
                        using (MemoryStream check = new MemoryStream(data)) using (Image im = Image.FromStream(check)) { }   // really a picture?
                        string dir = Path.Combine(IconStore.Folder, "quick");
                        Directory.CreateDirectory(dir);
                        string ext = type.Contains("png") ? ".png" : type.Contains("gif") ? ".gif" : type.Contains("webp") ? ".webp" : ".jpg";
                        string f = Path.Combine(dir, "link_" + ((uint)url.GetHashCode()).ToString("x8") + ext);
                        File.WriteAllBytes(f, data);
                        return f;
                    }
                    string html = Encoding.UTF8.GetString(data);
                    System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(html, "<meta[^>]+(?:property|name)=\"(?:og:image|twitter:image)\"[^>]+content=\"([^\"]+)\"", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (!m.Success) m = System.Text.RegularExpressions.Regex.Match(html, "<meta[^>]+content=\"([^\"]+)\"[^>]+(?:property|name)=\"(?:og:image|twitter:image)\"", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (!m.Success) return null;
                    url = System.Net.WebUtility.HtmlDecode(m.Groups[1].Value);
                }
            }
            return null;
        }

        void CloseQuick(QuickBox b)
        {
            quickBoxes.Remove(b);
            quickPos.Remove(b);
            quickAnchor.Remove(b);
            if (!settings.QuickSavePics)
                foreach (string n in b.Item.Pictures)
                {
                    bool used = false;
                    foreach (QuickBox o in quickBoxes) if (o.Item.Pictures.Contains(n)) used = true;
                    if (used) continue;
                    try
                    {
                        // only what TibiaTimers downloaded itself (a picture you dropped in from your own folders stays)
                        string f = IsPictureFile(n) ? (Path.GetFullPath(n).StartsWith(Path.GetFullPath(Path.Combine(IconStore.Folder, "quick"))) ? n : null)
                                                    : Path.Combine(IconStore.Folder, Wiki.WikiFileFor(n));
                        lock (creaturePics) { Bitmap old; if (creaturePics.TryGetValue(n, out old) && old != null) old.Dispose(); creaturePics.Remove(n); }
                        if (f != null && File.Exists(f)) File.Delete(f);
                    }
                    catch { }
                }
            if (!b.IsDisposed) b.Close();
        }

        void UpdateQuick(Rectangle client, bool show, bool grab)
        {
            if (quickBoxes.Count == 0) return;
            RefreshSpawnCards();
            if (quickBoxes.Exists(q => q.Item.Kind == "spawn")) PollPresence();   // who's online (once a minute)
            DateTime now = DateTime.Now;
            foreach (QuickBox b in quickBoxes.ToArray())
            {
                QuickItem it = b.Item;
                if (it.Kind == "timer" && now >= it.End)
                {
                    if (!it.Alerted)
                    {
                        it.Alerted = true;
                        if (settings.Sound && !string.IsNullOrEmpty(settings.QuickSound) && settings.QuickSound != "none") Sounds.Play(settings.QuickSound, settings.Volume);
                        b.FlashUntil = now.AddSeconds(6);
                    }
                    if ((now - it.End).TotalSeconds > settings.QuickKeep) { CloseQuick(b); continue; }
                }
                if (it.Kind == "raid" && it.Raid != null && now > it.Raid.Start.AddSeconds(it.Raid.Raid.LastSecond).AddMinutes(3)) { CloseQuick(b); continue; }
                if (it.Kind == "spawn" && settings.SpawnHidden) { if (b.Visible) b.Hide(); continue; }
                b.ShowPics = settings.QuickPics; b.MaxPics = settings.QuickMaxPics;
                b.ShowCity = settings.QuickCity; b.ShowNext = settings.QuickNext; b.ShowEnd = settings.QuickEnd; b.ShowMsg = settings.QuickMsg; b.ShowClock = settings.QuickClock;
                if (!b.Busy) b.SetClickThrough(!grab);
                b.ApplyOpacity(QuickOpacityOf(b));
                Point rel;
                if (!quickPos.TryGetValue(b, out rel)) rel = new Point(settings.QuickX, settings.QuickY);
                string qa;
                if (!quickAnchor.TryGetValue(b, out qa)) qa = "tl";
                b.Place(sz => TopLeft(client, rel, qa, sz), show && !client.IsEmpty, now);
            }
        }

        // ---- quick boxes survive updates and restarts (quick.txt in the settings folder) ----
        string quickSaved = null;
        DateTime quickSavedAt = DateTime.MinValue;

        static string Esc(string v) { return (v ?? "").Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\n", "\\n").Replace("|", "\\p"); }
        static string Unesc(string v) { return (v ?? "").Replace("\\p", "|").Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\\", "\\"); }

        void SaveQuick(bool now)
        {
            if (!now && (DateTime.UtcNow - quickSavedAt).TotalMilliseconds < 1000) return;
            quickSavedAt = DateTime.UtcNow;
            StringBuilder sb = new StringBuilder();
            foreach (QuickBox b in quickBoxes)
            {
                QuickItem it = b.Item;
                Point pos; quickPos.TryGetValue(b, out pos);
                string an; if (!quickAnchor.TryGetValue(b, out an)) an = "tl";
                List<string> pics = it.Pictures.ConvertAll(Esc);
                sb.Append(Esc(it.Kind)).Append('\t').Append(Esc(it.Title)).Append('\t').Append(string.Join("|", pics.ToArray())).Append('\t')
                  .Append(it.Start.Ticks).Append('\t').Append(it.End.Ticks).Append('\t').Append(it.Alerted ? "1" : "0").Append('\t')
                  .Append(it.Raid != null ? Esc(it.Raid.Raid.Name) : "").Append('\t').Append(it.Raid != null ? it.Raid.Index : 0).Append('\t')
                  .Append(it.Raid != null ? it.Raid.At.Ticks : 0).Append('\t').Append(Esc(it.Spawn)).Append('\t')
                  .Append(pos.X).Append('\t').Append(pos.Y).Append('\t').Append(an).Append('\n');
            }
            string text = sb.ToString();
            if (text == quickSaved) return;
            try { File.WriteAllText(Path.Combine(Settings.Dir, "quick.txt"), text); quickSaved = text; } catch { }
        }

        void RestoreQuick()
        {
            try
            {
                string f = Path.Combine(Settings.Dir, "quick.txt");
                if (!File.Exists(f)) return;
                DateTime now = DateTime.Now;
                foreach (string line in File.ReadAllLines(f))
                {
                    string[] p = line.Split('\t');
                    if (p.Length < 13) continue;
                    QuickItem it = new QuickItem();
                    it.Kind = Unesc(p[0]); it.Title = Unesc(p[1]);
                    foreach (string pic in p[2].Split('|')) if (pic.Length > 0) it.Pictures.Add(Unesc(pic));
                    it.Start = new DateTime(long.Parse(p[3])); it.End = new DateTime(long.Parse(p[4])); it.Alerted = p[5] == "1";
                    it.Spawn = Unesc(p[9]);
                    if (it.Kind == "raid")
                    {
                        string rn = Unesc(p[6]);
                        Raid rd = Raids.All.Find(x => x.Name == rn);
                        if (rd == null) continue;
                        RaidHit h = new RaidHit(); h.Raid = rd; h.Index = Math.Max(0, Math.Min(rd.Events.Count - 1, int.Parse(p[7]))); h.At = new DateTime(long.Parse(p[8]));
                        if (now > h.Start.AddSeconds(rd.LastSecond).AddMinutes(3)) continue;   // over meanwhile
                        it.Raid = h;
                    }
                    if (it.Kind == "timer" && (now - it.End).TotalSeconds > settings.QuickKeep) continue;   // ran out meanwhile
                    if (it.Kind == "spawn") it.CheckedAt = DateTime.MinValue;   // look up its bookings again right away
                    QuickBox b = NewQuickBox(it);
                    quickBoxes.Add(b);
                    quickPos[b] = new Point(int.Parse(p[10]), int.Parse(p[11]));
                    quickAnchor[b] = p[12];
                }
            }
            catch { }
        }

        int QuickOpacityOf(QuickBox b)
        {
            if (b.Item.Kind == "spawn" && settings.SpawnOpacity > 0) return settings.SpawnOpacity;
            return settings.QuickOpacity > 0 ? settings.QuickOpacity : Look.Opacity;
        }

        public void StopAllQuick() { foreach (QuickBox b in quickBoxes.ToArray()) CloseQuick(b); }

        // ================= OBS =================
        public readonly ObsLink obs = new ObsLink();
        public readonly OverlayServer overlay = new OverlayServer();
        StatusBadge badge;

        public DateTime badgeTestUntil = DateTime.MinValue;

        public void ApplyObsSettings()
        {
            ObsLink.LogFile = Path.Combine(Settings.Dir, "obs.log");
            obs.Port = settings.ObsPort;
            obs.Password = settings.ObsPassword;
            if (settings.ObsBadge) obs.Start(); else obs.Stop();

            if (settings.OverlayOn)
            {
                if (overlay.Running && overlay.Port != settings.OverlayPort) overlay.Stop();
                overlay.Port = settings.OverlayPort;
                overlay.Title = "TibiaTimers overlay";
                overlay.Frame = null;
                overlay.State = OverlayStateSafe;
                overlay.Box = k => { byte[] b; lock (boxPng) return boxPng.TryGetValue(k, out b) ? b : null; };
                overlay.Start();
            }
            else overlay.Stop();
        }

        public void RestartObs()
        {
            obs.Stop();
            ApplyObsSettings();
        }

        DateTime notRecSince = DateTime.MinValue, diskSince = DateTime.MinValue, rateSavedAt = DateTime.MinValue;

        void UpdateBadge(Rectangle client, bool show, bool grab)
        {
            bool test = DateTime.UtcNow < badgeTestUntil;
            bool recording = obs.Connected && obs.Recording;
            bool notRec = settings.ObsBadge && settings.BadgeNotRec && !recording;
            if (!notRec) notRecSince = DateTime.MinValue;
            else if (notRecSince == DateTime.MinValue) notRecSince = DateTime.UtcNow;
            // ---- recording drive running full? ----
            string disk = ""; bool diskRed = false, diskFlash = false;
            if (settings.ObsBadge && settings.BadgeDisk && obs.Connected && obs.FreeBytes >= 0)
            {
                double rate = obs.BytesPerSecond;
                if (rate > 0 && Math.Abs(rate - settings.LastRecRate) > settings.LastRecRate * 0.1 && (DateTime.UtcNow - rateSavedAt).TotalMinutes > 5)
                { settings.LastRecRate = rate; settings.Save(); rateSavedAt = DateTime.UtcNow; }
                if (rate <= 0) rate = settings.LastRecRate;
                double gb = obs.FreeBytes / 1073741824.0;
                double hours = rate > 0 ? obs.FreeBytes / rate / 3600.0 : -1;
                bool rec = obs.Recording;
                // recording: warn under ~4 h (or 50 GB if the speed isn't known yet); not recording: under ~24 h (or 100 GB)
                bool low = rec ? (hours >= 0 ? hours < 4 : gb < 50) : (hours >= 0 ? hours < 24 : gb < 100);
                if (low)
                {
                    disk = "DISK  " + (gb >= 10 ? ((int)gb).ToString() : gb.ToString("0.0")) + " GB" + (hours >= 0 ? "  ~" + (hours >= 10 ? ((int)hours).ToString() : hours.ToString("0.0")) + " h" : "");
                    diskRed = rec;
                    if (rec)
                    {
                        if (diskSince == DateTime.MinValue) diskSince = DateTime.UtcNow;
                        double sec = (DateTime.UtcNow - diskSince).TotalSeconds, every = Math.Max(1, settings.BadgeFlashEvery) * 60.0;
                        diskFlash = (sec % every) < 10 && (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
                    }
                }
                if (!low || !rec) diskSince = DateTime.MinValue;
            }
            bool want = test || notRec || disk.Length > 0 || (settings.ObsBadge && obs.Connected && ((obs.Streaming && settings.BadgeLive) || (obs.Recording && settings.BadgeRec)));
            if (!want)
            {
                if (badge != null && !badge.IsDisposed && badge.Visible) badge.Hide();
                return;
            }
            if (badge == null || badge.IsDisposed)
            {
                badge = new StatusBadge();
                badge.Dropped = p =>
                {
                    Rectangle c = TibiaWindow.ClientArea(tibiaHwnd);
                    if (c.IsEmpty) return;
                    settings.BadgeX = p.X - c.X; settings.BadgeY = p.Y - c.Y;
                    settings.Save();
                };
                badge.Resized = sc => { settings.BadgeScale = sc; settings.Save(); };
            }
            if (!badge.Busy) badge.Scale = settings.BadgeScale;
            badge.ShowTime = settings.BadgeTime;
            badge.Live = obs.Streaming && settings.BadgeLive;
            badge.LiveTime = ObsLink.Clock(obs.StreamNow);
            badge.Rec = (obs.Recording && settings.BadgeRec) || test;
            badge.NotRec = notRec && !test;
            // reminder: every few minutes the badge flashes red for 10 seconds (like a timer running out)
            bool flash = false;
            if (badge.NotRec && settings.BadgeNotRecFlash)
            {
                double sec = (DateTime.UtcNow - notRecSince).TotalSeconds, every = Math.Max(1, settings.BadgeFlashEvery) * 60.0;
                flash = sec >= every && (sec % every) < 10 && (DateTime.UtcNow.Millisecond / 250) % 2 == 0;
            }
            badge.FlashOn = flash || diskFlash;
            badge.Disk = disk;
            badge.DiskRed = diskRed;
            badge.RecPaused = obs.RecordPaused;
            badge.RecTime = test && !obs.Recording ? "0:00 (test)" : ObsLink.Clock(obs.RecordNow);
            if (test && client.IsEmpty) client = Screen.PrimaryScreen.Bounds;
            if (test) show = true;
            if (!badge.Busy) badge.SetClickThrough(!grab);
            badge.Place(new Point(client.X + settings.BadgeX, client.Y + settings.BadgeY), show && !client.IsEmpty);
        }

        // ---- OBS overlay: a list of the visible boxes; each box's picture is only made again when it changed ----
        readonly Dictionary<string, byte[]> boxPng = new Dictionary<string, byte[]>();
        readonly Dictionary<string, string> boxVer = new Dictionary<string, string>();

        string OverlayStateSafe()
        {
            string js = null;
            try { invoker.Invoke((Action)(() => js = OverlayState())); } catch { }
            return js;
        }

        string OverlayState()
        {
            Rectangle c = OverlayRect();
            if (c.IsEmpty) return "{\"w\":0,\"h\":0,\"boxes\":[]}";
            int dx = settings.OverlayDX, dy = settings.OverlayDY;
            StringBuilder sb = new StringBuilder();
            sb.Append("{\"w\":").Append(c.Width).Append(",\"h\":").Append(c.Height).Append(",\"boxes\":[");
            HashSet<string> alive = new HashSet<string>();
            bool first = true;
            int op = Math.Max(10, Math.Min(100, settings.ObsOpacity > 0 ? settings.ObsOpacity : Look.Opacity));
            foreach (TimerWindow w in AllWindows())
            {
                if (w.IsDisposed || !w.Visible || w.Width <= 0 || w.Height <= 0) continue;
                string k = "w" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(w);
                string v = w.PaintKey + "_" + w.Width + "x" + w.Height + "_" + op + "_" + Look.Style + Look.IconShape + Look.DrainRight;
                AddBox(sb, ref first, alive, k, v, w.Left - c.X + dx, w.Top - c.Y + dy, w.Width, w.Height, g => w.PaintTo(g), op);
            }
            if (settings.OutlinesInObs && outlines != null && !outlines.IsDisposed && outlines.Visible && outlines.GetZones != null)
            {
                OutlineWindow ow = outlines;
                foreach (OutlineWindow.Frame fr in ow.Frames())
                {
                    int burst = ow.BurstState(fr);
                    if (burst == 0 && fr.Kept && ow.Blink && !OutlineWindow.BlinkOn) continue;
                    Zone z = fr.Zones[0];
                    bool kept = fr.Kept;
                    Rectangle r = fr.Rect;
                    bool names = ow.ShowNames && !kept;
                    int lh = names ? 18 : 0;
                    int pad = kept ? 8 : 2;
                    Rectangle area = new Rectangle(r.X - pad, r.Y - pad, Math.Max(r.Width + pad * 2, names ? 160 : 0), r.Height + pad * 2 + lh);
                    Zone zz = z;
                    AddBox(sb, ref first, alive, "ol" + z.Id, kept + "_" + burst + "_" + names + "_" + r.X + "," + r.Y + "_" + r.Width + "x" + r.Height + zz.Name, ow.Left + area.X - c.X + dx, ow.Top + area.Y - c.Y + dy, area.Width, area.Height,
                           g => { g.TranslateTransform(-area.X, -area.Y); OutlineWindow.DrawZone(g, r, zz, false, kept, names, burst); }, 100);
                }
            }
            if (bookWin != null && !bookWin.IsDisposed && bookWin.Visible)
            {
                BookingsWindow bk = bookWin;
                int bop = Math.Max(10, Math.Min(100, settings.BookObsOpacity > 0 ? settings.BookObsOpacity : settings.BookOpacity > 0 ? settings.BookOpacity : Look.Opacity));
                AddBox(sb, ref first, alive, "bookings", bk.Version + "_" + bk.Width + "x" + bk.Height + "_" + bop, bk.Left - c.X + dx, bk.Top - c.Y + dy, bk.Width, bk.Height,
                       g => bk.PaintTo(g), bop);
            }
            foreach (QuickBox qb in quickBoxes)
            {
                if (qb.IsDisposed || !qb.Visible) continue;
                QuickBox q = qb;
                int qop = Math.Max(10, Math.Min(100, QuickOpacityOf(q)));
                AddBox(sb, ref first, alive, "quick" + q.GetHashCode(), q.Version + "_" + q.Width + "x" + q.Height + "_" + qop, q.Left - c.X + dx, q.Top - c.Y + dy, q.Width, q.Height, g => q.PaintTo(g), qop);
            }
            AddPictureBoxes(sb, ref first, alive, c, dx, dy);
            if (musicWin != null && !musicWin.IsDisposed && musicWin.Visible)
            {
                MusicWindow mw = musicWin;
                int mop = Math.Max(10, Math.Min(100, settings.MusicObsOpacity > 0 ? settings.MusicObsOpacity : settings.MusicOpacity > 0 ? settings.MusicOpacity : Look.Opacity));
                AddBox(sb, ref first, alive, "music", mw.Version + "_" + mw.Width + "x" + mw.Height + "_" + mop, mw.Left - c.X + dx, mw.Top - c.Y + dy, mw.Width, mw.Height,
                       g => mw.PaintTo(g), mop);
            }
            if (badge != null && !badge.IsDisposed && badge.Visible)
            {
                StatusBadge bd = badge;
                bool blink = (DateTime.UtcNow.Millisecond / 500) == 0;
                string v = bd.Live + bd.LiveTime + bd.Rec + bd.RecPaused + bd.RecTime + blink + bd.Width + "x" + bd.Height + bd.ShowTime;
                AddBox(sb, ref first, alive, "badge", v, bd.Left - c.X + dx, bd.Top - c.Y + dy, bd.Width, bd.Height,
                       g => StatusBadge.Draw(g, bd.Width, bd.Height, bd.Live, bd.LiveTime, bd.Rec, bd.RecPaused, bd.RecTime, bd.Scale, bd.ShowTime), 100);
            }
            sb.Append("]}");
            lock (boxPng)
                foreach (string k in new List<string>(boxPng.Keys))
                    if (!alive.Contains(k)) { boxPng.Remove(k); boxVer.Remove(k); }
            return sb.ToString();
        }

        readonly Dictionary<string, byte[]> pngCache = new Dictionary<string, byte[]>();
        void KeepPng(string v, byte[] png)
        {
            if (!v.StartsWith("PIC:") && !v.StartsWith("LBL:")) return;   // only pictures repeat (animation frames)
            if (pngCache.Count > 800) pngCache.Clear();
            pngCache[v] = png;
        }

        void AddBox(StringBuilder sb, ref bool first, HashSet<string> alive, string k, string v, int x, int y, int w, int h, Action<Graphics> paint, int opacity)
        {
            alive.Add(k);
            if (snapG != null)
            {
                // for TibiaSnap: drawn straight into one picture (no OBS files touched); not the LIVE / REC badge
                if (k == "badge" || w <= 0 || h <= 0) return;
                using (Bitmap b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics bg = Graphics.FromImage(b)) paint(bg);
                    using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                        cm.Matrix33 = Math.Max(5, Math.Min(100, opacity)) / 100f;
                        ia.SetColorMatrix(cm);
                        snapG.DrawImage(b, new Rectangle(x + snapOff.X, y + snapOff.Y, w, h), 0, 0, w, h, GraphicsUnit.Pixel, ia);
                    }
                }
                return;
            }
            string have;
            bool fresh;
            lock (boxPng) fresh = !boxVer.TryGetValue(k, out have) || have != v;
            byte[] cached;
            if (fresh && pngCache.TryGetValue(v, out cached))   // e.g. an animation frame seen before: no new picture needed
            {
                lock (boxPng) { boxPng[k] = cached; boxVer[k] = v; }
                fresh = false;
            }
            if (fresh)
            {
                using (Bitmap b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(b)) paint(g);
                    if (opacity < 100)
                        using (Bitmap o = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                        {
                            using (Graphics og = Graphics.FromImage(o))
                            using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                            {
                                System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                                cm.Matrix33 = opacity / 100f;
                                ia.SetColorMatrix(cm);
                                og.DrawImage(b, new Rectangle(0, 0, w, h), 0, 0, w, h, GraphicsUnit.Pixel, ia);
                            }
                            byte[] po = OverlayServer.Png(o);
                            lock (boxPng) { boxPng[k] = po; boxVer[k] = v; }
                            KeepPng(v, po);
                        }
                    else
                    {
                        byte[] pb = OverlayServer.Png(b);
                        lock (boxPng) { boxPng[k] = pb; boxVer[k] = v; }
                        KeepPng(v, pb);
                    }
                }
            }
            if (!first) sb.Append(',');
            first = false;
            sb.Append("{\"k\":\"").Append(k).Append("\",\"v\":\"").Append(Math.Abs(v.GetHashCode())).Append("\",\"x\":").Append(x)
              .Append(",\"y\":").Append(y).Append(",\"w\":").Append(w).Append(",\"h\":").Append(h).Append('}');
        }

        // ---- TibiaSnap asks for a picture of everything TibiaTimers shows over Tibia right now (only if you switched that on there) ----
        Graphics snapG;
        Point snapOff;
        SnapLink snapLink;

        public static string SnapFile { get { return Path.Combine(Settings.Dir, "snap_overlay.png"); } }

        bool SnapFrame()
        {
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (client.IsEmpty) return false;
            Rectangle c = OverlayRect();
            if (c.IsEmpty) c = client;
            try
            {
                using (Bitmap b = new Bitmap(client.Width, client.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(b))
                    {
                        g.Clear(Color.Transparent);
                        snapG = g;
                        snapOff = new Point(c.X - client.X - settings.OverlayDX, c.Y - client.Y - settings.OverlayDY);
                        try { OverlayState(); } finally { snapG = null; }
                    }
                    string tmp = SnapFile + ".tmp";
                    b.Save(tmp, System.Drawing.Imaging.ImageFormat.Png);
                    if (File.Exists(SnapFile)) File.Delete(SnapFile);
                    File.Move(tmp, SnapFile);
                }
                return true;
            }
            catch (Exception ex) { Perf.Note("picture for TibiaSnap failed: " + ex.Message); return false; }
        }

        // an invisible window TibiaSnap can find by its name and ask
        class SnapLink : NativeWindow
        {
            public Func<bool> Render;
            public Action TaskbarBack;   // Explorer (taskbar) restarted: the tray icon has to be put back
            [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int RegisterWindowMessage(string s);
            static readonly int WM_TASKBARCREATED = RegisterWindowMessage("TaskbarCreated");
            public SnapLink()
            {
                CreateParams cp = new CreateParams();
                cp.Caption = "TibiaTimers snap link";
                CreateHandle(cp);
            }
            protected override void WndProc(ref Message m)
            {
                if (m.Msg == 0x8000 + 77) { bool ok = false; try { ok = Render != null && Render(); } catch { } m.Result = new IntPtr(ok ? 1 : 0); return; }
                if (m.Msg == WM_TASKBARCREATED && WM_TASKBARCREATED != 0) { try { if (TaskbarBack != null) TaskbarBack(); } catch { } }
                base.WndProc(ref m);
            }
        }

        // picture of everything TibiaTimers shows on top of Tibia, transparent around it (for the OBS Browser Source)
        byte[] RenderFrameSafe()
        {
            byte[] png = null;
            try { invoker.Invoke((Action)(() => png = RenderFrame())); } catch { }
            return png;
        }

        // the area the OBS overlay picture covers: the whole monitor Tibia is on, or only Tibia's game area
        public Rectangle OverlayRect()
        {
            Rectangle client = TibiaWindow.ClientArea(tibiaHwnd);
            if (!settings.OverlayAreaPicked || settings.OverlayArea != "screen") return client; // game area, like OBS Game / Window Capture
            if (tibiaHwnd != IntPtr.Zero) return Screen.FromHandle(tibiaHwnd).Bounds;
            return Screen.PrimaryScreen.Bounds;
        }

        byte[] RenderFrame()
        {
            Rectangle c = OverlayRect();
            if (c.IsEmpty || c.Width < 50 || c.Height < 50) return null;
            using (Bitmap b = new Bitmap(c.Width, c.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Color.Transparent);
                    System.Drawing.Imaging.ColorMatrix cm = new System.Drawing.Imaging.ColorMatrix();
                    cm.Matrix33 = Math.Max(10, Math.Min(100, Look.Opacity)) / 100f;
                    using (System.Drawing.Imaging.ImageAttributes ia = new System.Drawing.Imaging.ImageAttributes())
                    {
                        ia.SetColorMatrix(cm);
                        foreach (TimerWindow w in AllWindows())
                        {
                            if (w.IsDisposed || !w.Visible || w.Width <= 0 || w.Height <= 0) continue; // (previews too: lining it up in OBS)
                            using (Bitmap wb = new Bitmap(w.Width, w.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                            {
                                using (Graphics wg = Graphics.FromImage(wb)) w.PaintTo(wg);
                                g.DrawImage(wb, new Rectangle(w.Left - c.X, w.Top - c.Y, w.Width, w.Height), 0, 0, w.Width, w.Height, GraphicsUnit.Pixel, ia);
                            }
                        }
                    }
                    if (badge != null && !badge.IsDisposed && badge.Visible)
                    {
                        GraphicsState gs = g.Save();
                        g.TranslateTransform(badge.Left - c.X, badge.Top - c.Y);
                        StatusBadge.Draw(g, badge.Width, badge.Height, badge.Live, badge.LiveTime, badge.Rec, badge.RecPaused, badge.RecTime, badge.Scale, badge.ShowTime, badge.NotRec, badge.FlashOn, badge.Disk, badge.DiskRed);
                        g.Restore(gs);
                    }
                }
                return OverlayServer.Png(b);
            }
        }

        void ExitApp()
        {
            SaveRunning(true);
            SaveQuick(true);
            tick.Stop();
            obs.Stop();
            overlay.Stop();
            Sounds.CloseAll();
            if (updateTimer != null) updateTimer.Stop();
            if (outlines != null && !outlines.IsDisposed) outlines.Close();
            StopAll();
            foreach (TimerWindow pv in previews) if (!pv.IsDisposed) pv.Close();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }

        // little hourglass icon drawn in code
        static Icon MakeIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush frame = new SolidBrush(Color.FromArgb(232, 178, 54)))
                {
                    g.FillRectangle(frame, 6, 2, 20, 4);
                    g.FillRectangle(frame, 6, 26, 20, 4);
                }
                using (SolidBrush glass = new SolidBrush(Color.FromArgb(110, 195, 255)))
                {
                    g.FillPolygon(glass, new Point[] { new Point(8, 6), new Point(24, 6), new Point(16, 16) });
                    g.FillPolygon(glass, new Point[] { new Point(16, 16), new Point(24, 26), new Point(8, 26) });
                }
                using (SolidBrush sand = new SolidBrush(Color.FromArgb(240, 210, 120)))
                    g.FillPolygon(sand, new Point[] { new Point(16, 19), new Point(22, 26), new Point(10, 26) });

                IntPtr h = bmp.GetHicon();
                Icon tmp = Icon.FromHandle(h);
                Icon result = (Icon)tmp.Clone();
                tmp.Dispose();
                DestroyIcon(h);
                return result;
            }
        }
    }

    // ======================================================================
    // Small message box in the corner. Never takes focus away from Tibia and
    // can't be hidden by Windows notification settings / Do Not Disturb.
    // ======================================================================
    class Toast : Form
    {
        const int WS_EX_TOPMOST = 0x8, WS_EX_TOOLWINDOW = 0x80, WS_EX_NOACTIVATE = 0x08000000;
        static Toast current;
        readonly System.Windows.Forms.Timer life;

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        // call on the UI thread
        public static void Popup(string text, bool warning)
        {
            if (current != null && !current.IsDisposed) current.Close();
            current = new Toast(text, warning);
            current.Show();
        }

        Toast(string text, bool warning)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(28, 28, 32);
            Opacity = 0.94;

            Panel accent = new Panel();
            accent.Dock = DockStyle.Left;
            accent.Width = 5;
            accent.BackColor = warning ? Color.FromArgb(230, 90, 70) : Color.FromArgb(232, 178, 54);
            Controls.Add(accent);

            Label l = new Label();
            l.AutoSize = true;
            l.MaximumSize = new Size(420, 0);
            l.Font = new Font("Segoe UI", 10f);
            l.ForeColor = Color.White;
            l.Text = text;
            l.Location = new Point(16, 10);
            Controls.Add(l);

            Size pref = l.GetPreferredSize(new Size(420, 0));
            ClientSize = new Size(pref.Width + 32, pref.Height + 20);

            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.Right - Width - 16, wa.Bottom - Height - 16);

            l.Click += (s, e) => Close();
            Click += (s, e) => Close();

            life = new System.Windows.Forms.Timer();
            life.Interval = warning ? 5000 : 2200;
            life.Tick += (s, e) => { life.Stop(); Close(); };
            life.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            life.Stop();
            life.Dispose();
            base.OnFormClosed(e);
        }
    }

    // ======================================================================
    // "Press a key" window for choosing the hotkey
    // ======================================================================
    class HotkeyForm : Form
    {
        public Keys PickedKey = Keys.None;
        public Keys PickedMods = Keys.None;

        public HotkeyForm(string current)
        {
            Text = "TibiaTimers - Set key";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(400, 130);
            KeyPreview = true;

            Label hint = new Label();
            hint.Dock = DockStyle.Fill;
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.Font = new Font("Segoe UI", 10f);
            hint.Text = "Now: " + current + "\n\nPress the key (or combo like Ctrl+F5) you use\nin Tibia for this slot.\n\nEsc = cancel";
            Controls.Add(hint);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            Keys mods = keyData & Keys.Modifiers;

            if (key == Keys.Escape && mods == Keys.None)
            {
                DialogResult = DialogResult.Cancel;
                return true;
            }
            if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu ||
                key == Keys.LWin || key == Keys.RWin || key == Keys.None)
                return true;

            PickedKey = key;
            PickedMods = mods;
            DialogResult = DialogResult.OK;
            return true;
        }
    }

}
