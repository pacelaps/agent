PaceLaps Agent: operator guide
==============================

The agent runs on a session admin's PC and types race control's commands into iRacing. It doesn't modify iRacing.

You need Windows 10 or 11 (64-bit), iRacing, session admin rights and a steward account.

It only connects out, over HTTPS (port 443). No port to open.


Install
-------

1. Unzip the folder anywhere.
2. Start pacelaps-agent.exe. It isn't code-signed yet, so Windows may warn you: click "More info", then "Run anyway".
   Check the download first: https://pacelaps.com/download ("Check the download").
3. It sits next to the clock (maybe under the ^ arrow). Click it to open the window. Its badge shows the state:
     grey   asleep
     blue   self-test
     amber  ready, no session yet
     green  in a session
     red    a problem: open the window

No Windows administrator rights needed. If iRacing runs as administrator, start the agent that way too, or it can't
type.


Pair (once per PC)
------------------

"Pair", open the pairing page, sign in as a steward and enter the code. The window shows when it's approved.


In a session
------------

1. Join the session in iRacing as an admin.
2. "Activate". The self-test types !help and asks, in front of iRacing, whether it got a reply.
3. Green: you're in. A notification says if this agent sends the commands. You can drive: iRacing comes to the front
   only for the self-test and the rare retry.
4. After the race: "Sleep".

Use borderless windowed mode, and no chat macro or control on a plain key (letter, digit, #, +, ! or space).

If the self-test fails, the Self-test screen names the step and why.

Without admin rights the agent is view only: replays, no commands.

A new league is verified when a league admin's agent joins its session as session admin. Until then the agent can't
open a league session for it.

Notifications show at the bottom right and never take the focus. Exclusive fullscreen hides them.


Settings
--------

Changes apply at the next Activate.

- Start with Windows: off by default. Starts asleep.
- Look for updates: daily, on downloads.pacelaps.com. Sends nothing about you.
- Type in the background: on by default. Turn it off if commands stop arriving.
- League id: hosted sessions only.
- Local failsafe: off by default. Only if your league asks. It also starts when only your connection drops. A steward
  ends it in race control.
- Chat macros: optional. Enter the slots exactly as in iRacing.


When something is wrong
-----------------------

- Open the window: it says what's wrong.
- Can't reach Race Control: nothing to do. Race events are sent once it's back.
- Asked for a log? "Open the log folder" in the icon's menu, then send the newest agent-*.log. Logs hold no passwords
  or tokens.

More: https://pacelaps.com/docs/race-control/troubleshooting
Still stuck? support@pacelaps.com


Update
------

A notification and the icon's menu show a new version. "Sleep", exit (the icon's menu), replace pacelaps-agent.exe,
start it. Pairing and settings stay.


Remove
------

1. Turn off "Start with Windows".
2. Exit the agent and delete its folder.
3. Delete %LOCALAPPDATA%\PaceLaps\Agent (pairing, settings, logs).
4. Revoke the agent in Race Control: account menu, "Agents".


Licence
-------

PaceLaps Agent is free software under the GNU GPL version 3 (LICENSE.txt). The libraries and fonts it contains and
their licences: THIRD-PARTY-NOTICES.txt. Source code: https://github.com/pacelaps/agent
