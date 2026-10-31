import React from 'react';
import { INTRODUCTION } from '../shorts/00-introduction/scenes';
import { GETTING_STARTED } from '../shorts/01-getting-started/scenes';
import { COMMANDS } from '../shorts/02-commands/scenes';
import { QUICKMENU_LAUNCHER } from '../shorts/03-quickmenu-launcher/scenes';
import { MACROS_TEXTS } from '../shorts/04-macros-texts/scenes';
import { KBOARD } from '../shorts/05-kboard/scenes';
import { EVENTS } from '../shorts/06-events/scenes';
import { WINDOWS_CLIPBOARD_SCREEN } from '../shorts/07-windows-clipboard-screen/scenes';
import { VOICE } from '../shorts/08-voice/scenes';
import { PHONE_REMOTE } from '../shorts/09-phone-remote/scenes';
import { CALENDAR_MAIL } from '../shorts/10-calendar-mail/scenes';
import { TELEGRAM } from '../shorts/11-telegram/scenes';
import { MEET_THE_ASSISTANTS } from '../shorts/12-meet-the-assistants/scenes';
import { BRAIN } from '../shorts/13-brain/scenes';
import { TOOLS } from '../shorts/14-tools/scenes';
import { MEMORY_KNOWLEDGE } from '../shorts/15-memory-knowledge/scenes';
import { VOICE_PERSONALITY } from '../shorts/16-voice-personality/scenes';
import { CREATE_YOUR_ASSISTANT } from '../shorts/17-create-your-assistant/scenes';

/** A short video (shorts/<id>): the picture of each chapter of its script, and the background colours of its chapters. */
export type Short = { scenes: Record<string, React.FC>; moods?: Record<string, readonly [string, string, string]> };

/** The short videos, by the id of their folder in shorts/ (tools/tts.py --short <id>, node render.mjs --short <id>). */
export const SHORTS: Record<string, Short> = {
  '00-introduction': INTRODUCTION,
  '01-getting-started': GETTING_STARTED,
  '02-commands': COMMANDS,
  '03-quickmenu-launcher': QUICKMENU_LAUNCHER,
  '04-macros-texts': MACROS_TEXTS,
  '05-kboard': KBOARD,
  '06-events': EVENTS,
  '07-windows-clipboard-screen': WINDOWS_CLIPBOARD_SCREEN,
  '08-voice': VOICE,
  '09-phone-remote': PHONE_REMOTE,
  '10-calendar-mail': CALENDAR_MAIL,
  '11-telegram': TELEGRAM,
  '12-meet-the-assistants': MEET_THE_ASSISTANTS,
  '13-brain': BRAIN,
  '14-tools': TOOLS,
  '15-memory-knowledge': MEMORY_KNOWLEDGE,
  '16-voice-personality': VOICE_PERSONALITY,
  '17-create-your-assistant': CREATE_YOUR_ASSISTANT,
};
