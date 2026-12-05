import { describe, expect, it } from 'vitest';
import { applyAction, canDo, foundCity, tradeQuote, TRADE_LOT, type Action, type State } from '../src/engine';
import { world } from './helpers';

function pair(aiOther = true): State {
  const s = world();
  foundCity(s, 0, 4, 4); foundCity(s, 1, 16, 12);
  s.players[1].ai = aiOther; s.wars = [];
  for (const p of s.players) { p.techs.push('trade'); p.gold = 200; p.explored.fill(1); }
  return s;
}
const buy = (g: number): Action => ({ type: 'trade', player: 1, give: { kind: 'gold', n: g }, get: { kind: 'iron', n: TRADE_LOT } });

describe('trading between realms', () => {
  it('a computer player sells at its quote, once a turn, and not for less', () => {
    const s = pair(); s.players[1].stock.iron = 20;
    const g = tradeQuote(s, 0, 1, 'buy', 'iron')!;
    expect(canDo(s, buy(g - 1))).toMatch(/decline/);
    expect(canDo(s, buy(g))).toBeNull();
    applyAction(s, buy(g));
    expect(s.players[0].stock.iron).toBe(5); expect(s.players[1].stock.iron).toBe(15);
    expect(s.players[0].gold).toBe(200 - g); expect(s.players[1].gold).toBe(200 + g);
    expect(canDo(s, buy(g))).toMatch(/One deal a turn/);
  });
  it('a trade route between the realms gives a fair price', () => {
    const s = pair(); s.players[1].stock.iron = 12;
    const before = tradeQuote(s, 0, 1, 'buy', 'iron')!;
    s.routes.push({ owner: 0, from: s.cities[0].id, to: s.cities[1].id, toOwner: 1, until: 99 });
    expect(tradeQuote(s, 0, 1, 'buy', 'iron')!).toBeLessThan(before);
  });
  it('is refused at war, without Trade, and beyond what either side holds', () => {
    const s = pair(); s.players[1].stock.iron = 3;
    expect(canDo(s, buy(500))).toMatch(/Not enough gold/);
    expect(canDo(s, buy(100))).toMatch(/too little iron/);
    s.players[1].stock.iron = 20; s.players[0].stock.iron = 18;
    expect(canDo(s, buy(150))).toMatch(/No room/);
    s.players[0].stock.iron = 0;
    s.wars.push({ a: 0, b: 1, since: 1 });
    expect(canDo(s, buy(150))).toMatch(/war/);
    s.wars = []; s.players[0].techs = s.players[0].techs.filter((t) => t !== 'trade');
    expect(canDo(s, buy(150))).toMatch(/Trade/);
  });
  it('a deal put to a person waits for an answer', () => {
    const s = pair(false); s.players[0].stock.iron = 10;
    const sell: Action = { type: 'trade', player: 1, give: { kind: 'iron', n: 5 }, get: { kind: 'gold', n: 40 } };
    applyAction(s, sell);
    expect(s.deals).toHaveLength(1); expect(s.players[0].stock.iron).toBe(10);
    expect(canDo(s, sell)).toBeTruthy();
    s.current = 1;
    expect(canDo(s, { type: 'deal', player: 0, accept: true })).toBeNull();
    applyAction(s, { type: 'deal', player: 0, accept: true });
    expect(s.deals).toHaveLength(0);
    expect(s.players[1].stock.iron).toBe(5); expect(s.players[1].gold).toBe(160); expect(s.players[0].gold).toBe(240);
    expect(JSON.parse(JSON.stringify(s))).toEqual(s);
  });
});
