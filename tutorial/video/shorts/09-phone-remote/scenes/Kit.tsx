import React from 'react';
import { useCurrentFrame } from 'remotion';
import { Fluent, KdIcon } from '../../../src/components/Icon';
import { Phone, PhoneScreens } from '../../../src/components/Phone';
import { Sfx } from '../../../src/components/Sfx';
import { ease, OUT, pop } from '../../../src/lib/anim';
import { C, SANS } from '../../../src/theme';

/** The phone's screen width (its real screenshots are 412 wide: everything on it is drawn ×PW/412). */
export const PW = 430;
export const PH = PW * (892 / 412);
const K = PW / 412;

/**
 * The phone with the real web app: its screens slide in one after another ([frame, screenshot]); `children` is drawn on
 * its screen in the screenshots' own pixels (412 × 892), like a finger touching it.
 */
export const PhoneStage: React.FC<{ screens: Array<[number, string]>; x?: number; y?: number; scale?: number; enter?: number; children?: React.ReactNode }> = ({ screens, x = 560, y = 540, scale = 0.86, enter = 0, children }) => {
  const f = useCurrentFrame();
  const k = pop(f, enter, { damping: 15, stiffness: 120 });
  return (
    <div style={{
      position: 'absolute', left: x, top: y, transform: `translate(-50%, -50%) translateY(${(1 - k) * 260}px) scale(${scale * (0.9 + 0.1 * k)}) rotate(${Math.sin(f / 60) * 0.8}deg)`,
      opacity: Math.min(1, k * 1.5),
    }}>
      <Phone width={PW}>
        <PhoneScreens width={PW} screens={screens} />
        <div style={{ position: 'absolute', left: 0, top: 0, width: 412, height: 892, transform: `scale(${K})`, transformOrigin: '0 0' }}>{children}</div>
      </Phone>
    </div>
  );
};

/** A finger on the phone's screen (in the screenshots' pixels): it comes, presses and goes. */
export const Touch: React.FC<{ x: number; y: number; at: number; hold?: number }> = ({ x, y, at, hold = 10 }) => {
  const f = useCurrentFrame();
  const k = Math.min(ease(f, at - 6, at + 2, OUT), 1 - ease(f, at + hold, at + hold + 8));
  if (k <= 0) return null;
  const ring = ease(f, at, at + 14, OUT);
  return (
    <>
      <div style={{ position: 'absolute', left: x - 22, top: y - 22, width: 44, height: 44, borderRadius: 22, background: 'rgba(255,255,255,0.32)', border: '2.5px solid rgba(255,255,255,0.85)', opacity: k, transform: `scale(${0.75 + 0.25 * k})` }} />
      {f >= at && <div style={{ position: 'absolute', left: x - 22, top: y - 22, width: 44, height: 44, borderRadius: 22, border: `2.5px solid ${C.accentText}`, opacity: 1 - ring, transform: `scale(${1 + ring * 1.4})` }} />}
    </>
  );
};

export type Point = { at: number; icon: string; color: string; title: string; sub?: string };

/**
 * What the phone does, one row at a time beside it: each row comes in at its cue and stays lit while it is the one being
 * said (until the next one comes).
 */
export const Points: React.FC<{ points: Point[]; x?: number; y?: number; width?: number }> = ({ points, x = 1000, y = 540, width = 760 }) => {
  const f = useCurrentFrame();
  const gap = 18, row = 112;
  const height = points.length * row + (points.length - 1) * gap;
  return (
    <div style={{ position: 'absolute', left: x, top: y - height / 2, width, display: 'flex', flexDirection: 'column', gap, fontFamily: SANS }}>
      {points.map((p, i) => {
        const k = pop(f, p.at - 8, { damping: 15 });
        const next = points[i + 1]?.at ?? Infinity;
        const lit = f >= p.at - 4 && f < next - 4 ? 1 : 0;
        return (
          <div key={p.title} style={{
            display: 'flex', alignItems: 'center', gap: 22, height: row, padding: '0 26px', boxSizing: 'border-box', borderRadius: 24,
            background: lit ? 'linear-gradient(180deg, rgba(56,50,34,0.97), rgba(40,36,28,0.97))' : 'rgba(30,30,36,0.9)',
            border: `1.5px solid ${lit ? 'rgba(242,193,74,0.7)' : C.line2}`, boxShadow: lit ? '0 20px 50px rgba(224,168,21,0.18)' : '0 16px 40px rgba(0,0,0,0.35)',
            opacity: Math.min(1, k * 1.4) * (lit || f < p.at ? 1 : 0.62), transform: `translateX(${(1 - k) * 60}px) scale(${0.96 + 0.04 * lit})`, transition: 'none',
          }}>
            <KdIcon icon={p.icon} color={p.color} size={62} />
            <div style={{ minWidth: 0 }}>
              <div style={{ fontSize: 31, fontWeight: 750, color: C.text }}>{p.title}</div>
              {p.sub && <div style={{ fontSize: 21, color: C.dim, marginTop: 4 }}>{p.sub}</div>}
            </div>
          </div>
        );
      })}
      {points.map(p => <Sfx key={p.at} at={p.at - 8} name="pop" volume={0.14} />)}
    </div>
  );
};

/** A card with an icon and a line or two, popping in (the PC, the Android app, a destination). */
export const Card: React.FC<{ at: number; icon: string; color: string; title: string; sub?: string; style?: React.CSSProperties; fluent?: boolean }> = ({ at, icon, color, title, sub, style, fluent }) => {
  const f = useCurrentFrame();
  const k = pop(f, at, { damping: 14 });
  return (
    <div style={{
      position: 'absolute', display: 'flex', alignItems: 'center', gap: 18, padding: '20px 28px', borderRadius: 22, fontFamily: SANS,
      background: 'rgba(34,34,40,0.96)', border: `1.5px solid ${C.line2}`, boxShadow: '0 24px 60px rgba(0,0,0,0.45)',
      opacity: Math.min(1, k * 1.4), transform: `scale(${0.85 + 0.15 * k})`, ...style,
    }}>
      {fluent ? <Fluent name={icon} size={46} color={C.accentText} /> : <KdIcon icon={icon} color={color} size={58} />}
      <div>
        <div style={{ fontSize: 28, fontWeight: 800, color: C.text, whiteSpace: 'nowrap' }}>{title}</div>
        {sub && <div style={{ fontSize: 20, color: C.dim, whiteSpace: 'nowrap' }}>{sub}</div>}
      </div>
    </div>
  );
};

/** The clicks of the screens changing (one per screen after the first). */
export const ScreenClicks: React.FC<{ screens: Array<[number, string]> }> = ({ screens }) => (
  <>{screens.slice(1).map(([at]) => <Sfx key={at} at={at} name="click" volume={0.16} />)}</>
);
