# Voice and conversation

The assistant answers **aloud** as well as in writing. Its voices are downloaded once and work without internet.
*Settings → Assistant → Voice*.

To *talk to* it you use K-Desktop's speech recognition (wake words, a key to talk…): see [Voice](../k-desktop/voice.md)
and [Talking to it](index.md#talking-to-it). With K-Desktop's voice turned off, the assistant does not listen either.

## Its voice

![Settings → Assistant → Voice](../../images/en/assistant-voice.png)

Everything is on one page:

| Setting | |
|---|---|
| **Language** | The one it answers and speaks in, even if you talk to it in another. The voices offered are of this language |
| **Voice** | Who says it aloud: only the ones that speak the language are listed |
| **Model** | Whether the chosen voice is downloaded, how much it takes, **Download** or **Delete** |
| **Model voice** | One of the voices of that model (for Piper, also who speaks, when a voice has several) |
| **Try** | Says the sentence of the box with the voice as it is set |
| **Speed** and **Volume** | |

| Voice | |
|---|---|
| **None (text only)** | It does not speak aloud |
| **Paradee** (the default) | A small Kokoro: about 8.5 MB, very fast, four voices (`af_heart` first). **English only** |
| **Kokoro** | The most natural one. English and Spanish. About 325 MB, plus half a megabyte per voice |
| **Piper** | Voices in English and Spanish, from 20 to 115 MB each; high-quality ones sound better (low-quality ones are not offered) |

In English Kokoro, and Paradee and Piper always, need **espeak-ng** (GPL licence, 9 MB), downloaded with the
voice.

> [!NOTE]
> If the chosen voice cannot speak (it is not downloaded yet, or it does not speak the chosen language), the assistant
> **does not speak**: only the text. The page says so. Nothing else is used instead.

The first time the module is on with its voice missing, K-Desktop asks whether to download it. If you say no, nothing
is downloaded and it does not ask again by itself.

While the assistant answers, the volume of the other programs stays down (with *Turn the volume down while you speak*),
and it does not take its own voice for an order.

## The conversation

- **Fixed phrases** need no AI: «stop» / «never mind» cancels what it is doing; «repeat that»; «undo that»; «repeat the last
  command».
- **Questions back**: if it asks you something («Chrome or Edge?») after a spoken order, it listens a few seconds for your
  answer, without the wake word.
- **Permission by voice**: when something asks first, answer «yes», «no» or «yes, and don't ask again».
- **«Think it over»** makes it think harder; **«that's wrong»** makes it check again (see [Brain](brain.md#thinking-harder)).
- **While it thinks** it may say «One moment» if the answer takes a little.
- **«Write what I say»** starts dictation: what you say next is typed where the cursor is.
- **Everything is in the chat** of *Panel → Assistant*, whichever way you said it, and a *Stop* button.

## Long answers

When you ask for something long («explain it in detail», «make me a list», «write me an email», «summarise…») it **says
only a short summary** and writes the whole text on a **reading sheet**. There you can **Copy** it, **Save as a note**,
or have it **read to you** (*Read it to me* / *Stop*). **Continue in the chat** opens the chat window. In the chat,
*Read it all* opens it again.

## The «Assistant: say» action

In a command or an event, **Assistant: say** makes the assistant say something aloud and in its chat, without the AI
(«The backup has finished»).

To have it **read what you select**, write `{selection}` as the text and give the command a hotkey: select a text in any
program, press the hotkey and the assistant reads it with its voice. A long text is read **whole**, and stays on its
reading sheet. You cut it like any other answer: «stop», «be quiet» or another order. If nothing is selected, a notice
says so.
