type Child = Node | string | null | undefined | false;

/** Tiny element builder: h('button.primary', { onclick }, 'Start'). */
export function h<K extends keyof HTMLElementTagNameMap>(spec: K | `${K}.${string}`, props: Record<string, any> | null = null, ...kids: (Child | Child[])[]): HTMLElementTagNameMap[K] {
  const [tag, ...classes] = (spec as string).split('.');
  const el = document.createElement(tag) as HTMLElementTagNameMap[K];
  if (classes.length) el.className = classes.join(' ');
  if (props) for (const [k, v] of Object.entries(props)) {
    if (v === undefined || v === null || v === false) continue;
    if (k.startsWith('on')) el.addEventListener(k.slice(2), v);
    else if (k === 'style') el.setAttribute('style', v);
    else if (k === 'class') el.className += ` ${v}`;
    else if (k in el) (el as any)[k] = v;
    else el.setAttribute(k, String(v));
  }
  for (const kid of kids.flat()) if (kid) el.append(kid);
  return el;
}

export const sleep = (ms: number) => new Promise<void>((r) => setTimeout(r, ms));

/** A button that must be tapped twice: the first tap changes its label, the second acts. */
export function confirmButton(cls: string, label: string, armed: string, act: () => void, id?: string): HTMLButtonElement {
  let on = false;
  const b = h(`button.${cls}` as 'button', {
    onclick: () => {
      if (on) return act();
      on = true; b.textContent = armed; b.classList.add('armed');
      setTimeout(() => { on = false; b.textContent = label; b.classList.remove('armed'); }, 2500);
    },
  }, label);
  if (id) b.id = id;
  return b;
}
