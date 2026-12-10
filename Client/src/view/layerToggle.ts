import type { Container } from 'pixi.js';

/** A button and a key that show and hide a map layer. */
export class LayerToggle {
  constructor(layer: Container, controls: HTMLElement, label: string, key: string) {
    const button = document.createElement('button');
    button.textContent = label;
    button.className = 'active';
    controls.appendChild(button);

    const toggle = () => {
      layer.visible = !layer.visible;
      button.classList.toggle('active', layer.visible);
    };
    button.addEventListener('click', () => {
      toggle();
      // Otherwise the space key would press the button again instead of pausing.
      button.blur();
    });
    window.addEventListener('keydown', (e) => {
      if (e.code === key) toggle();
    });
  }
}
