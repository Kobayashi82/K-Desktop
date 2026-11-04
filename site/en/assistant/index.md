# The assistant

The assistant is K-Desktop itself: you talk or write to it in plain language and it does it, using your commands and its
tools. «Empty the recycle bin, stop the music and open YouTube», «what do I have tomorrow?», «tell me when the download
finishes».

It has no character on the desktop: what it is doing (listening, thinking, running a tool…) shows on the OSD and in
*Panel → Assistant*. It runs in a process of its own, without administrator rights.

> [!NOTE]
> The assistant module is optional. While it is off, K-Desktop loads nothing of it and behaves exactly as without it.

## Turning it on

1. *Settings → Assistant →* **Turn on the assistant module**.
2. The first time, K-Desktop asks whether to download its voice (by default Paradee, a few megabytes). If you say no,
   nothing is downloaded: it answers in writing until you download a voice in [Voice](voice.md).
3. In [Brain](brain.md), choose the model it thinks with (or download one).
4. In *Settings → Assistant → How you talk to it*, give it one or more **wake words** and a **key to talk**.

## Settings → Assistant

![Settings → Assistant](../../images/en/assistant-settings.png)

- **Turn on the assistant module**, and how it is doing.
- **Where you are**: for the weather when no place is said.
- **Ask before doing something**: never, only risky things (power, scripts…), or also the first time.
- **How you talk to it**: its wake words and its key to talk. It can have several words: **Add** one of the recorded
  ones (one of your commands' says *(K-Desktop commands)* and moves to the assistant) or record a new one; the ✕ of each
  one leaves it for nobody. A recorded word belongs to one owner: your commands, the assistant or nobody. If one of its
  words is switched off in *Wake words*, or always-on listening is off, it says so. With K-Desktop's voice turned off,
  the assistant does not listen either.
- **Personality → Edit**: the instructions its AI gets, in a window of their own. *Reset* brings back
  K-Desktop's; *Save* keeps yours.

Brain, voice, *What it knows* (memory, notes and documents) and tools have their own pages in the same group.

## Panel → Assistant

![Panel → Assistant](../../images/en/assistant-panel.png)

- How it is doing, what it is doing now and its model, in one line.
- **Settings**, **Free the brain** (only when something is in the graphics card) and **Disable**: it neither listens
  nor answers until you **Enable** it again, and its models (the brain's and the voice's) leave the memory and the
  graphics card; the module stays on, and they load again when you enable it and talk to it. To turn all of it
  off, use *Settings → Assistant → Turn on the assistant module*.
- Its **chat**, written or spoken, with a *Stop* button.
- Its **Activity**: what it did, with undo.
- The technical details: its process, memory and processor, **Restart** and **View the log**.

## Talking to it

| How | |
|---|---|
| **Its wake words** | Say one and then the order |
| **Its key to talk** | Hold it and speak |
| **Writing** | The chat in *Panel → Assistant*, the chat window, or the box that *Assistant: ask* without text opens |
| **Phone** | The *Assistant* tab of the web app, written or spoken |
| **Telegram** | Written or with voice notes, answered in its own voice (see [Telegram](../k-desktop/telegram.md)) |
| **Commands** | *Assistant: ask* sends it a text; the answer can be said, pasted over the selection, copied, shown on a sheet or kept in `{result}` |

## What happens when you ask

1. **Fixed phrases** go first, without AI: «what time is it?», «set a timer for 10 minutes», «remember that…», «open
   youtube.com», «what's playing?», «weather tomorrow», «free the brain»… They answer in a moment.
2. **Your commands**: if what you said names one of your commands clearly, it runs.
3. Otherwise **the AI** answers, choosing among its [tools](tools.md) the ones that fit. Several things in one order are
   done one after another.

Risky things (closing programs, deleting files, shutting down) ask first with a small window, by voice too («yes» / «no» /
«yes, and don't ask again»), as set in *Ask before doing something*.
