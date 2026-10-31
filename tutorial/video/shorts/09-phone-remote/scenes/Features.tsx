import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Fluent, KdIcon } from '../../../src/components/Icon';
import { Sfx } from '../../../src/components/Sfx';
import { glide, pop } from '../../../src/lib/anim';
import { t } from '../../../src/lib/i18n';
import { useBeats } from '../../../src/lib/timeline';
import { C, SANS } from '../../../src/theme';
import { Card, PhoneStage, Points, ScreenClicks, Touch } from './Kit';

/** Chapter «Your commands»: the list, a command's sheet, the QuickMenus. */
export const Control: React.FC = () => {
  const B = useBeats();
  const c = B('commands');
  const h = B('hold');
  const m = B('menus');
  const screens: Array<[number, string]> = [[0, 'all'], [h.cue('hold') + 6, 'cmd-sheet'], [m.cue('menus') - 4, 'menus'], [m.cue('sub') + 4, 'menus-sub']];
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} enter={-30}>
        <Touch x={200} y={640} at={c.cue('result')} />
        <Touch x={200} y={640} at={h.cue('hold') - 10} hold={24} />
        <Touch x={150} y={392} at={m.cue('sub') - 6} />
      </PhoneStage>
      <Points points={[
        { at: c.cue('favorites'), icon: 'star_24_filled', color: 'gold', title: t('Favorites and most used'), sub: t('At the top of Commands') },
        { at: c.cue('search'), icon: 'search_24_filled', color: 'blue', title: t('Search and filters'), sub: t('By QuickMenu, or Not in a QuickMenu') },
        { at: h.cue('hold'), icon: 'hand_left_24_filled', color: 'orange', title: t('Hold a command'), sub: t('Favorite · Ask first · Run') },
        { at: m.cue('menus'), icon: 'apps_list_24_filled', color: 'purple', title: t('Your QuickMenus'), sub: t('As on the PC, with their submenus') },
      ]} />
      <ScreenClicks screens={screens} />
    </AbsoluteFill>
  );
};

/** Chapter «Touchpad and keyboard»: the pad with a finger, the special keys and their editor, the magnifier. */
export const Pad: React.FC = () => {
  const f = useCurrentFrame();
  const B = useBeats();
  const p = B('pad');
  const k = B('keys');
  const z = B('zoom');
  const screens: Array<[number, string]> = [[0, 'pad'], [k.cue('special') - 4, 'pad-keys'], [k.cue('order') - 4, 'keys-editor'], [z.from - 4, 'pad']];
  // One finger draws a loop on the pad while it is talked about.
  const loop = Math.max(0, f - p.cue('touchpad'));
  const fx = 206 + Math.cos(loop / 12) * 90;
  const fy = 360 + Math.sin(loop / 9) * 120;
  const moving = f > p.cue('touchpad') && f < p.cue('two') - 6;
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} enter={-30}>
        {moving && <div style={{ position: 'absolute', left: fx - 26, top: fy - 26, width: 52, height: 52, borderRadius: 26, background: 'radial-gradient(circle, rgba(242,193,74,0.5), rgba(242,193,74,0) 70%)', boxShadow: '0 0 0 2px rgba(242,193,74,0.6)' }} />}
        <Touch x={170} y={330} at={p.cue('two')} />
        <Touch x={240} y={330} at={p.cue('two')} />
        <Touch x={339} y={88} at={k.cue('keyboard') - 4} />
        <Touch x={386} y={88} at={z.cue('zoom') - 4} />
      </PhoneStage>
      <Points points={[
        { at: p.cue('touchpad'), icon: 'cursor_24_filled', color: 'sky', title: t('Move, tap, scroll'), sub: t('Two fingers: scroll or right-click') },
        { at: p.cue('gestures'), icon: 'hand_draw_24_filled', color: 'indigo', title: t('Three and four fingers'), sub: t('Windows, task view, desktops · pinch to zoom') },
        { at: k.cue('keyboard'), icon: 'keyboard_24_filled', color: 'teal', title: t('Keyboard and special keys'), sub: t('Ctrl, Alt, Esc, F keys… in your order') },
        { at: z.cue('zoom'), icon: 'zoom_in_24_filled', color: 'green', title: t('Magnifier'), sub: t('Zooms the PC’s screen around the mouse') },
      ]} />
      <ScreenClicks screens={screens} />
    </AbsoluteFill>
  );
};

/** The media notification of the Android app (drawn): what plays, with its buttons, on the phone's lock screen. */
const Notification: React.FC<{ at: number }> = ({ at }) => {
  const f = useCurrentFrame();
  const k = glide(f, at - 8, 22);
  return (
    <div style={{
      position: 'absolute', left: 1000, top: 760, width: 720, display: 'flex', alignItems: 'center', gap: 20, padding: '20px 24px', boxSizing: 'border-box', borderRadius: 26, fontFamily: SANS,
      background: 'linear-gradient(135deg, rgba(60,30,80,0.97), rgba(24,22,40,0.97))', border: `1.5px solid ${C.line2}`, boxShadow: '0 24px 60px rgba(0,0,0,0.5)',
      opacity: k, transform: `translateY(${(1 - k) * 50}px)`,
    }}>
      <div style={{ width: 84, height: 84, borderRadius: 14, background: 'linear-gradient(160deg,#1b1046,#5b1f6e 45%,#e2546b 75%,#ffb35c)' }} />
      <div style={{ flex: 1, minWidth: 0 }}>
        <div style={{ fontSize: 18, color: C.dim }}>K-Desktop · ALEX-PC</div>
        <div style={{ fontSize: 26, fontWeight: 800, color: C.text }}>Midnight Drive</div>
        <div style={{ fontSize: 20, color: C.dim }}>The Neon Lights</div>
      </div>
      {['previous_24_filled', 'pause_24_filled', 'next_24_filled'].map(i => <Fluent key={i} name={i} size={38} color={C.text} />)}
    </div>
  );
};

/** Chapter «Music and volume»: what plays, the volume, the audio output and each program's volume. */
export const Media: React.FC = () => {
  const B = useBeats();
  const p = B('playing');
  const v = B('volume');
  const n = B('notice');
  const screens: Array<[number, string]> = [[0, 'audio'], [v.cue('output') + 4, 'audio-output'], [v.cue('apps') + 4, 'audio-apps'], [n.from - 4, 'audio']];
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} enter={-30}>
        <Touch x={200} y={386} at={p.cue('cover') + 10} />
        <Touch x={160} y={528} at={v.cue('volume')} hold={16} />
        <Touch x={347} y={88} at={v.cue('output') - 6} />
        <Touch x={306} y={88} at={v.cue('apps') - 6} />
      </PhoneStage>
      <Points y={420} points={[
        { at: p.cue('media'), icon: 'music_note_2_24_filled', color: 'pink', title: t('What plays on the PC'), sub: t('Cover, progress and its buttons') },
        { at: v.cue('volume'), icon: 'speaker_2_24_filled', color: 'teal', title: t('The PC’s volume'), sub: t('Tap or drag the bar') },
        { at: v.cue('output'), icon: 'headphones_sound_wave_24_filled', color: 'purple', title: t('Audio output'), sub: t('Speakers, headphones, the TV…') },
        { at: v.cue('apps'), icon: 'options_24_filled', color: 'orange', title: t('Volume by app'), sub: t('Like Windows’ volume mixer') },
      ]} />
      <Notification at={n.cue('notification')} />
      <Sfx at={n.cue('notification') - 8} name="pop-high" volume={0.18} />
      <ScreenClicks screens={screens} />
    </AbsoluteFill>
  );
};

/** Chapter «Assistant and Agenda»: the chat (photos, the three dots, written or spoken), the agenda and what the PC sends. */
export const More: React.FC = () => {
  const B = useBeats();
  const a = B('assistant');
  const g = B('agenda');
  const i = B('inbox');
  const screens: Array<[number, string]> = [
    [0, 'assistant-answer'], [a.cue('photos') - 4, 'assistant-attach'], [a.cue('written') - 6, 'assistant'], [a.cue('written') + 30, 'assistant-answer'],
    [g.cue('agenda') - 4, 'agenda'], [g.cue('month') - 4, 'agenda-month'], [i.cue('received') - 8, 'inbox'],
  ];
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} enter={-30}>
        <Touch x={28} y={752} at={a.cue('photos') - 10} />
        <Touch x={84} y={136} at={g.cue('month') - 8} />
      </PhoneStage>
      <Points points={[
        { at: a.cue('assistant'), icon: 'chat_24_filled', color: 'indigo', title: t('Talk to your assistants'), sub: t('Write, or use the microphone') },
        { at: a.cue('photos'), icon: 'camera_24_filled', color: 'pink', title: t('Photos and files'), sub: t('Camera · Gallery · File') },
        { at: g.cue('agenda'), icon: 'calendar_ltr_24_filled', color: 'orange', title: t('Agenda'), sub: t('List or month, and new events') },
        { at: i.cue('send'), icon: 'mail_inbox_24_filled', color: 'gold', title: t('Received from the PC'), sub: t('Send to phone: a text, a link, a file') },
      ]} />
      <ScreenClicks screens={screens} />
    </AbsoluteFill>
  );
};

/** The list of PCs of the Android app (drawn): one on, one off that it can wake. */
const PcList: React.FC<{ at: number; wake: number }> = ({ at, wake }) => {
  const f = useCurrentFrame();
  const k = glide(f, at - 8, 22);
  const w = pop(f, wake - 6, { damping: 12 });
  const row = (name: string, sub: string, on: boolean, extra?: React.ReactNode) => (
    <div style={{ display: 'flex', alignItems: 'center', gap: 16, padding: '16px 20px', borderRadius: 18, background: 'rgba(255,255,255,0.05)' }}>
      <KdIcon icon="desktop_24_filled" color={on ? 'gold' : 'gray'} size={50} />
      <div style={{ flex: 1 }}>
        <div style={{ fontSize: 25, fontWeight: 750, color: C.text }}>{name}</div>
        <div style={{ fontSize: 19, color: on ? C.success : C.dim }}>{sub}</div>
      </div>
      {extra}
    </div>
  );
  return (
    <div style={{
      position: 'absolute', left: 1000, top: 700, width: 720, display: 'flex', flexDirection: 'column', gap: 12, padding: 20, boxSizing: 'border-box', borderRadius: 26,
      fontFamily: SANS, background: 'rgba(30,30,36,0.95)', border: `1.5px solid ${C.line2}`, boxShadow: '0 24px 60px rgba(0,0,0,0.5)', opacity: k, transform: `translateY(${(1 - k) * 50}px)`,
    }}>
      {row('ALEX-PC', t('Connected'), true)}
      {row(t('LIVING-ROOM-PC'), t('Off'), false, (
        <div style={{ display: 'flex', alignItems: 'center', gap: 8, padding: '10px 18px', borderRadius: 14, background: `linear-gradient(180deg, ${C.gold1}, ${C.gold2})`, color: '#1a1306', fontSize: 21, fontWeight: 800, transform: `scale(${0.9 + 0.1 * w})` }}>
          <Fluent name="power_24_filled" size={24} color="#1a1306" /> {t('Turn on')}
        </div>
      ))}
    </div>
  );
};

/** Chapter «The PC at the top»: refresh, power, its usage, several PCs. */
export const Pc: React.FC = () => {
  const B = useBeats();
  const s = B('sheet');
  const u = B('usage');
  const w = B('switch');
  const screens: Array<[number, string]> = [[0, 'all'], [s.cue('pc') + 6, 'pc-sheet']];
  return (
    <AbsoluteFill>
      <PhoneStage screens={screens} enter={-30}>
        <Touch x={90} y={32} at={s.cue('pc') - 4} />
      </PhoneStage>
      <Points y={400} points={[
        { at: s.cue('refresh'), icon: 'arrow_sync_24_filled', color: 'blue', title: t('Refresh'), sub: t('Everything again, from the PC') },
        { at: s.cue('power'), icon: 'power_24_filled', color: 'red', title: t('Power'), sub: t('Lock · Sleep · Restart · Shut down') },
        { at: u.cue('usage'), icon: 'gauge_24_filled', color: 'green', title: t('PC usage'), sub: t('CPU · RAM · GPU · VRAM') },
      ]} />
      <PcList at={w.cue('several')} wake={w.cue('wake')} />
      <Sfx at={w.cue('several') - 8} name="whoosh-short" volume={0.18} />
      <ScreenClicks screens={screens} />
    </AbsoluteFill>
  );
};

/** Chapter «One more thing»: Share → K-Desktop on the phone, and where each thing ends up on the PC. */
export const Tip: React.FC = () => {
  const f = useCurrentFrame();
  const B = useBeats();
  const tip = B('tip');
  const sheet = glide(f, tip.cue('share') - 10, 20);
  const pick = pop(f, tip.cue('kd') - 4, { damping: 12 });
  const apps: Array<[string, string, string]> = [['mail_24_filled', 'blue', 'Gmail'], ['chat_24_filled', 'green', 'WhatsApp'], ['send_24_filled', 'sky', 'Telegram'], ['k', 'gold', 'K-Desktop']];
  return (
    <AbsoluteFill>
      <PhoneStage screens={[[0, 'all']]} enter={-30}>
        <div style={{ position: 'absolute', inset: 0, background: `rgba(0,0,0,${0.55 * sheet})` }} />
        <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 300, borderRadius: '28px 28px 0 0', background: '#1e1e24', transform: `translateY(${(1 - sheet) * 320}px)`, padding: '24px 22px', boxSizing: 'border-box', fontFamily: SANS }}>
          <div style={{ fontSize: 22, fontWeight: 700, color: C.text, marginBottom: 22 }}>{t('Share')}</div>
          <div style={{ display: 'flex', justifyContent: 'space-between' }}>
            {apps.map(([icon, color, name]) => {
              const kd = icon === 'k';
              return (
                <div key={name} style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 8, width: 84, transform: kd ? `scale(${1 + 0.15 * pick})` : undefined }}>
                  {kd
                    ? <div style={{ width: 64, height: 64, borderRadius: 16, background: `linear-gradient(180deg, ${C.gold1}, ${C.gold2})`, display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: 38, fontWeight: 900, color: '#1a1306', boxShadow: pick > 0 ? `0 0 0 ${4 * pick}px rgba(242,193,74,0.5)` : 'none' }}>K</div>
                    : <KdIcon icon={icon} color={color} size={64} />}
                  <span style={{ fontSize: 15, color: C.text }}>{name}</span>
                </div>
              );
            })}
          </div>
        </div>
        {f > tip.cue('kd') - 10 && <Touch x={362} y={706} at={tip.cue('kd') - 4} />}
      </PhoneStage>
      <Card at={tip.cue('link') - 8} icon="globe_24_filled" color="blue" title={t('A link')} sub={t('opens in the PC’s browser')} style={{ left: 1000, top: 280 }} />
      <Card at={tip.cue('text') - 8} icon="clipboard_paste_24_filled" color="teal" title={t('A text')} sub={t('goes to its clipboard')} style={{ left: 1000, top: 460 }} />
      <Card at={tip.cue('file') - 8} icon="arrow_download_24_filled" color="green" title={t('A file')} sub={t('lands in its Downloads')} style={{ left: 1000, top: 640 }} />
      <Sfx at={tip.cue('share') - 10} name="whoosh-short" volume={0.18} />
      <Sfx at={tip.cue('kd') - 4} name="click" volume={0.2} />
      {['link', 'text', 'file'].map(c => <Sfx key={c} at={tip.cue(c) - 8} name="pop" volume={0.16} />)}
    </AbsoluteFill>
  );
};
