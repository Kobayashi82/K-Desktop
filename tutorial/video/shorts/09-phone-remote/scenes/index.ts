import { ShortEnd } from '../../../src/components/Short';
import type { Short } from '../../../src/shorts';
import { MOODS } from '../../../src/theme';
import { Control, Media, More, Pad, Pc, Tip } from './Features';
import { Hook } from './Hook';
import { Pair } from './Pair';

/** Tutorial 09, «The phone as a remote»: pairing, commands, touchpad, music, assistant and agenda, the PC at the top. */
export const PHONE_REMOTE: Short = {
  scenes: { hook: Hook, pair: Pair, control: Control, pad: Pad, media: Media, more: More, pc: Pc, tip: Tip, end: ShortEnd },
  moods: {
    hook: MOODS.intro,
    pair: MOODS.settings,
    control: MOODS.commands,
    pad: MOODS.remote,
    media: MOODS.voice,
    more: MOODS.assistants,
    pc: MOODS.remote,
    tip: MOODS.events,
    end: MOODS.outro,
  },
};
