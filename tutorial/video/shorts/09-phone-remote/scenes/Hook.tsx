import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { ShortAgenda, ShortTitle } from '../../../src/components/Short';
import { Sfx } from '../../../src/components/Sfx';
import { ease, IN, keys } from '../../../src/lib/anim';
import { t } from '../../../src/lib/i18n';
import { useBeats } from '../../../src/lib/timeline';
import { PhoneStage, ScreenClicks } from './Kit';

/** The phone comes up and runs through the app as the idea is said (commands, touchpad, music, assistant), then the title. */
export const Hook: React.FC = () => {
  const f = useCurrentFrame();
  const B = useBeats();
  const idea = B('idea');
  const plan = B('plan');
  const screens: Array<[number, string]> = [
    [0, 'all'], [idea.cue('phone') - 4, 'all'], [idea.cue('phone') + 20, 'pad'], [idea.cue('music') - 4, 'audio'], [idea.cue('assistant') - 4, 'assistant-answer'],
  ];
  const away = ease(f, idea.to - 14, idea.to + 8, IN);
  return (
    <AbsoluteFill>
      <div style={{ position: 'absolute', inset: 0, opacity: 1 - away, transform: `translateY(${-away * 60}px)` }}>
        <PhoneStage screens={screens} x={960} y={560} scale={0.82} enter={idea.cue('couch') - 10} />
      </div>
      {f > idea.to - 6 && <ShortTitle at={idea.to - 4} y={keys(f, [[plan.from - 10, 440], [plan.from + 16, 380]])} />}
      {f > plan.from - 10 && (
        <ShortAgenda y={820} items={[
          { label: t('Pair your phone'), icon: 'qr_code_24_filled', color: 'gold', at: plan.cue('pair') },
          { label: t('What it does'), icon: 'phone_24_filled', color: 'sky', at: plan.cue('use') },
          { label: t('Extras'), icon: 'sparkle_24_filled', color: 'purple', at: plan.cue('more') },
        ]} />
      )}
      <Sfx at={idea.cue('couch') - 10} name="whoosh" volume={0.22} />
      <ScreenClicks screens={screens.slice(1)} />
    </AbsoluteFill>
  );
};
