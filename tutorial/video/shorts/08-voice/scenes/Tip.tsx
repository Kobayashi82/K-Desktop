import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { CaptureShot } from '../../../src/components/Capture';
import { Part } from '../../../src/components/Chapter';
import { Fluent } from '../../../src/components/Icon';
import { Sfx } from '../../../src/components/Sfx';
import { ease, OUT, pop } from '../../../src/lib/anim';
import { t } from '../../../src/lib/i18n';
import { BeatTimes, useBeats, useChapter } from '../../../src/lib/timeline';
import { TalkPart } from '../../../src/scenes/voice/Talk';
import { WizardPart } from '../../../src/scenes/voice/Wizard';
import { C, SANS } from '../../../src/theme';
import { PhoneStage, Touch } from '../../09-phone-remote/scenes/Kit';

/** The phone as the microphone: the real web app's talk button, and its sheet while it listens. */
const PhonePart: React.FC<{ b: BeatTimes }> = ({ b }) => {
  const f = useCurrentFrame();
  const tap = b.cue('phone') + 16;
  const screens: Array<[number, string]> = [[0, 'all'], [tap + 4, 'voice']];
  const listen = ease(f, tap + 4, tap + 16, OUT);
  const chip = (cue: string, label: string, y: number) => {
    const c = pop(f, b.cue(cue) - 6, { damping: 14 });
    return (
      <div style={{
        position: 'absolute', left: 1240, top: y, display: 'flex', alignItems: 'center', gap: 12, padding: '14px 26px', borderRadius: 30, fontFamily: SANS, fontSize: 32, fontWeight: 700,
        color: C.text, background: 'rgba(30,30,36,0.95)', border: `1.5px solid ${C.line2}`, opacity: Math.min(1, c * 1.4), transform: `translateX(${(1 - c) * 40}px)`,
      }}>
        <Fluent name={cue === 'android' ? 'phone_24_filled' : 'globe_24_filled'} size={34} color={C.teal} /> {label}
      </div>
    );
  };
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} x={760} y={540} scale={0.84} enter={b.cue('phone') - 10}>
        <Touch x={328} y={32} at={tap} />
        {/* The orb's ring breathing while it listens */}
        {[0, 1].map(i => {
          const r = ((f + i * 20) % 40) / 40;
          return <div key={i} style={{ position: 'absolute', left: 206 - 58, top: 713 - 58, width: 116, height: 116, borderRadius: 58, border: `3px solid ${C.accentText}`, opacity: listen * (1 - r) * 0.8, transform: `scale(${1 + r * 0.45})` }} />;
        })}
      </PhoneStage>
      {chip('phone', t('Web app'), 400)}
      {chip('android', t('Android app'), 500)}
      <Sfx at={b.cue('phone') - 10} name="whoosh-short" volume={0.22} />
      <Sfx at={tap} name="click" volume={0.2} />
      <Sfx at={b.cue('android') - 6} name="pop" volume={0.2} />
    </AbsoluteFill>
  );
};

/** Chapter «Hands free»: hold or tap the key, the wake word, the phone, and recording your own word (the long video's scenes). */
export const Tip: React.FC = () => {
  const B = useBeats();
  const { durationInFrames } = useChapter();
  const phone = B('phone');
  const own = B('own');
  const wakewords = own.cue('wakewords');
  const wizardFrom = wakewords + 46;
  return (
    <AbsoluteFill>
      <Part from={0} to={phone.from - 6} first><TalkPart intro={B('intro')} two={B('two')} wake={B('wake')} /></Part>
      <Part from={phone.from - 6} to={own.from - 6}><PhonePart b={phone} /></Part>
      {/* Settings › Wake words, on the real page */}
      <Part from={own.from - 6} to={wizardFrom}>
        <CaptureShot name="settings-wake"
          shots={[{ at: own.from - 6, x: 960, y: 540, s: 1.0 }, { at: own.from, dur: 40, x: 760, y: 420, s: 1.35 }]}
          focus={[{ from: wakewords - 8, to: wizardFrom + 10, rect: [262, 170, 266, 48] }]} />
      </Part>
      <Part from={wizardFrom} to={durationInFrames} last><WizardPart own={own} /></Part>
    </AbsoluteFill>
  );
};
