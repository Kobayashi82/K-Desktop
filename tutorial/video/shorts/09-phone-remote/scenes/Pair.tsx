import React from 'react';
import { AbsoluteFill, Img, staticFile, useCurrentFrame } from 'remotion';
import { CaptureShot, Focus, useCapture } from '../../../src/components/Capture';
import { Part } from '../../../src/components/Chapter';
import { Sfx } from '../../../src/components/Sfx';
import { glide, inOut, pop } from '../../../src/lib/anim';
import { t } from '../../../src/lib/i18n';
import { useBeats, useChapter } from '../../../src/lib/timeline';
import { C, SANS } from '../../../src/theme';
import { Card, PhoneStage } from './Kit';

const blips = (focus: Focus[]) => focus.map(x => <Sfx key={x.from} at={x.from} name="blip" volume={0.12} />);

/** Settings › Web app on the PC (settings-web.png): the page, the web server and the touchpad. */
const TurnOn: React.FC = () => {
  const B = useBeats();
  const b = B('turnon');
  const focus: Focus[] = [
    { from: b.cue('settings') - 4, to: b.cue('server') - 4, rect: [262, 420, 278, 46], label: t('Web app'), at: 'right' },
    { from: b.cue('server') - 4, to: b.cue('touchpad') - 4, rect: [572, 136, 958, 42] },
    { from: b.cue('touchpad') - 4, to: b.to + 30, rect: [572, 320, 958, 42] },
  ];
  return (
    <>
      <CaptureShot name="settings-web" focus={focus}
        shots={[
          { at: 0, x: 960, y: 540, s: 0.96, rx: 6 },
          { at: 4, dur: 30, x: 960, y: 540, s: 1.0, rx: 0 },
          { at: b.cue('server') - 14, dur: 30, x: 1050, y: 300, s: 1.45 },
        ]} />
      {blips(focus)}
    </>
  );
};

/** «Pair a device»: the QR on the PC, the phone scanning it and pairing (works only once). */
const Scan: React.FC = () => {
  const f = useCurrentFrame();
  const B = useBeats();
  const b = B('scan');
  const qr = useCapture('pair-qr');
  const qrIn = glide(f, b.from - 6, 22);
  const scanAt = b.cue('scan');
  const paired = scanAt + 45;
  const scanning = inOut(f, scanAt - 4, paired, 6);
  const once = pop(f, b.cue('once') - 6, { damping: 12 });
  return (
    <AbsoluteFill>
      <div style={{ position: 'absolute', left: 1180, top: 540, transform: `translate(-50%, -50%) scale(${1.25 * (0.9 + 0.1 * qrIn)})`, opacity: qrIn }}>
        {/* Only the top of the window: the code and its QR. */}
        <div style={{ width: qr.width, height: 420, overflow: 'hidden', borderRadius: 14, boxShadow: '0 40px 100px rgba(0,0,0,0.6), 0 0 0 1px rgba(255,255,255,0.1)' }}>
          <Img src={staticFile(qr.file)} style={{ width: qr.width, height: qr.height, display: 'block' }} />
        </div>
      </div>
      <PhoneStage screens={[[0, 'pair'], [paired, 'all']]} x={480} enter={b.from - 2}>
        {scanning > 0 && (
          <div style={{ position: 'absolute', inset: 0, background: `rgba(0,0,0,${0.86 * scanning})` }}>
            <div style={{ position: 'absolute', left: 86, top: 280, width: 240, height: 240, border: `4px solid ${C.accentText}`, borderRadius: 24, opacity: scanning }}>
              <div style={{ position: 'absolute', left: 10, right: 10, top: 10 + ((f - scanAt) * 6) % 214, height: 3, background: C.accentText, boxShadow: `0 0 12px ${C.accentText}` }} />
            </div>
            <div style={{ position: 'absolute', left: 0, right: 0, top: 560, textAlign: 'center', fontFamily: SANS, fontSize: 22, fontWeight: 700, color: 'white', opacity: scanning }}>CYN8-QF25</div>
          </div>
        )}
      </PhoneStage>
      <div style={{ position: 'absolute', left: 1180, top: 860, transform: `translateX(-50%) rotate(-3deg) scale(${once})`, opacity: once, padding: '14px 26px', borderRadius: 16, background: C.accentText, fontFamily: SANS, fontSize: 30, fontWeight: 800, color: '#1a1306', whiteSpace: 'nowrap' }}>
        {t('Works only once')}
      </div>
      <Sfx at={b.from - 6} name="whoosh-short" volume={0.2} />
      <Sfx at={scanAt} name="blip" volume={0.2} />
      <Sfx at={paired} name="chime" volume={0.24} />
    </AbsoluteFill>
  );
};

/** Any browser, the home screen, or the Android app that the PC carries and updates. */
const Apps: React.FC = () => {
  const B = useBeats();
  const b = B('apps');
  return (
    <AbsoluteFill>
      <PhoneStage screens={[[0, 'all']]} x={480} enter={-30} />
      <Card at={b.cue('browser') - 8} icon="globe_24_filled" color="blue" title={t('Any browser')} sub={t('Chrome, Edge, Safari, Firefox…')} style={{ left: 900, top: 250 }} />
      <Card at={b.cue('home') - 8} icon="phone_24_filled" color="sky" title={t('On the home screen')} sub={t('Installed like an app (HTTPS)')} style={{ left: 900, top: 420 }} />
      <Card at={b.cue('android') - 8} icon="phone_desktop_24_filled" color="green" title={t('K-Desktop for Android')} sub={t('Settings › Mobile app › Save the APK…')} style={{ left: 900, top: 590 }} />
      <Card at={b.cue('updates') - 8} icon="arrow_sync_24_filled" color="gold" title={t('Updated by your PC')} sub={t('No store needed')} style={{ left: 980, top: 760 }} />
      <Sfx at={b.cue('browser') - 8} name="pop" volume={0.16} />
      <Sfx at={b.cue('home') - 8} name="pop" volume={0.16} />
      <Sfx at={b.cue('android') - 8} name="pop-high" volume={0.16} />
      <Sfx at={b.cue('updates') - 8} name="chime" volume={0.16} />
    </AbsoluteFill>
  );
};

/** Chapter «Pair your phone». */
export const Pair: React.FC = () => {
  const B = useBeats();
  const { durationInFrames } = useChapter();
  return (
    <AbsoluteFill>
      <Part from={0} to={B('scan').from - 4} first><TurnOn /></Part>
      <Part from={B('scan').from - 4} to={B('apps').from - 4}><Scan /></Part>
      <Part from={B('apps').from - 4} to={durationInFrames} last><Apps /></Part>
    </AbsoluteFill>
  );
};
