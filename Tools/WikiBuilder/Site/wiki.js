// Arama: dizin arama.js içindedir (f dosya, t başlık, s bölüm, x metin). Site dosyadan açılınca da çalışır.
{
  const input = document.getElementById('search');
  const box = document.getElementById('results');
  const maxResults = 12;
  let active = -1;

  // Türkçe harfler sadeleşir: "celik" yazan "Çelik"i bulur.
  const plain = text => text.toLocaleLowerCase('tr').replace(/ı/g, 'i').normalize('NFD').replace(/[\u0300-\u036f]/g, '');
  const entries = window.WIKI.map(entry => ({ ...entry, title: plain(entry.t), text: plain(entry.x) }));

  const score = (entry, query) =>
    entry.title === query ? 4 : entry.title.startsWith(query) ? 3 : entry.title.includes(query) ? 2 : entry.text.includes(query) ? 1 : 0;

  const close = () => { box.hidden = true; active = -1; };

  const show = () => {
    const query = plain(input.value.trim());
    active = -1;
    if (query.length < 2) { close(); return; }
    const found = entries.map(entry => [score(entry, query), entry]).filter(item => item[0] > 0)
      .sort((a, b) => b[0] - a[0]).slice(0, maxResults);
    box.replaceChildren(...found.map(([, entry]) => {
      const link = document.createElement('a');
      const section = document.createElement('span');
      link.href = entry.f;
      link.textContent = entry.t;
      section.textContent = entry.s;
      link.append(section);
      return link;
    }));
    if (!found.length) {
      const none = document.createElement('p');
      none.textContent = 'Sonuç yok.';
      box.append(none);
    }
    box.hidden = false;
  };

  input.addEventListener('input', show);
  box.addEventListener('click', close);
  input.addEventListener('keydown', event => {
    const links = [...box.querySelectorAll('a')];
    if (event.key === 'Escape') close();
    if (event.key === 'Enter' && links.length) links[Math.max(0, active)].click();
    if ((event.key === 'ArrowDown' || event.key === 'ArrowUp') && links.length) {
      event.preventDefault();
      active = (active + (event.key === 'ArrowDown' ? 1 : -1) + links.length) % links.length;
      links.forEach((link, i) => link.classList.toggle('on', i === active));
      links[active].scrollIntoView({ block: 'nearest' });
    }
  });
  document.addEventListener('click', event => { if (!event.target.closest('.search')) close(); });
}

// Ülke haritası: yakınlaştırma, sürükleme ve şehir kartı.
const country = document.querySelector('.country');
if (country) {
  const frame = country.querySelector('.frame');
  const stage = country.querySelector('.stage');
  const zoomStep = 1.8;
  const maxZoom = 12;
  const dragThreshold = 5;
  const cardGap = 12;
  const cityGap = 24;
  let scale = 1;
  let offset = { x: 0, y: 0 };
  let selected = null;
  let drag = null;
  let wasDragged = false;

  const clamp = (value, min, max) => Math.max(min, Math.min(max, value));

  // Şehrin ortası, haritanın genişlik ve yüksekliğinin payı olarak.
  const placeOf = city => {
    const box = city.getBoundingClientRect();
    const whole = stage.getBoundingClientRect();
    return { x: (box.left + box.width / 2 - whole.left) / whole.width, y: (box.top + box.height / 2 - whole.top) / whole.height };
  };

  // Kart haritanın üstünde, şehrin yanında açılır; çerçeveden taşmaz.
  const placeCard = () => {
    const card = country.querySelector('.card:not([hidden])');
    if (!card || !selected) return;
    const place = placeOf(selected);
    const whole = stage.getBoundingClientRect();
    const edge = frame.getBoundingClientRect();
    const x = whole.left - edge.left + place.x * whole.width;
    const y = whole.top - edge.top + place.y * whole.height;
    const right = x + cityGap;
    const left = right + card.offsetWidth + cardGap <= edge.width ? right : x - cityGap - card.offsetWidth;
    card.style.left = clamp(left, cardGap, edge.width - card.offsetWidth - cardGap) + 'px';
    card.style.top = clamp(y - card.offsetHeight / 2, cardGap, Math.max(cardGap, edge.height - card.offsetHeight - cardGap)) + 'px';
  };

  // Harita çerçevesinin dışına sürüklenmez.
  const move = (x, y) => {
    const spareX = Math.max(0, (stage.offsetWidth - frame.clientWidth) / 2);
    const spareY = Math.max(0, (stage.offsetHeight - frame.clientHeight) / 2);
    offset = { x: clamp(x, -spareX, spareX), y: clamp(y, -spareY, spareY) };
    stage.style.setProperty('--x', offset.x + 'px');
    stage.style.setProperty('--y', offset.y + 'px');
    placeCard();
  };

  // Yakınlaşınca seçili şehir ortaya gelir; seçili şehir yoksa görünen yerin ortası korunur.
  const zoom = factor => {
    const next = clamp(scale * factor, 1, maxZoom);
    const place = selected ? placeOf(selected) : { x: 0.5 - offset.x / stage.offsetWidth, y: 0.5 - offset.y / stage.offsetHeight };
    scale = next;
    stage.style.setProperty('--z', scale);
    frame.classList.toggle('zoomed', scale > 1);
    move((0.5 - place.x) * stage.offsetWidth, (0.5 - place.y) * stage.offsetHeight);
  };

  country.querySelectorAll('[data-zoom]').forEach(button =>
    button.addEventListener('click', () => zoom(button.dataset.zoom === 'in' ? zoomStep : 1 / zoomStep)));
  frame.addEventListener('pointerdown', event => {
    wasDragged = false;
    drag = { x: event.clientX, y: event.clientY, offset };
  });
  window.addEventListener('pointermove', event => {
    if (!drag || scale === 1) return;
    const dx = event.clientX - drag.x;
    const dy = event.clientY - drag.y;
    wasDragged = wasDragged || Math.hypot(dx, dy) > dragThreshold;
    if (wasDragged) move(drag.offset.x + dx, drag.offset.y + dy);
  });
  window.addEventListener('pointerup', () => { drag = null; });
  window.addEventListener('pointercancel', () => { drag = null; });
  new ResizeObserver(() => move(offset.x, offset.y)).observe(frame);

  const select = id => {
    country.querySelectorAll('.card').forEach(card => { card.hidden = card.id !== 'c' + id; });
    selected = id ? country.querySelector('.city[data-city="' + id + '"]') : null;
    placeCard();
  };

  // Tablodaki ve aramadaki şehir bağlantısı (#c300) kartı açar.
  const openFromAddress = () => {
    if (/^#c\d+$/.test(location.hash)) {
      select(location.hash.slice(2));
      setTimeout(() => frame.scrollIntoView({ block: 'center' }));
    }
  };

  const cityOf = event => event.target.closest('[data-city]')?.dataset.city;
  frame.addEventListener('click', event => { if (!wasDragged && cityOf(event)) select(cityOf(event)); });
  frame.addEventListener('keydown', event => { if (event.key === 'Enter' && cityOf(event)) select(cityOf(event)); });
  country.addEventListener('click', event => { if (event.target.closest('.close')) select(''); });
  document.addEventListener('keydown', event => { if (event.key === 'Escape') select(''); });
  // Aynı bağlantıya ikinci tıklama adresi değiştirmez; kart yine açılsın.
  document.addEventListener('click', event => { if (event.target.closest('a[href*="#c"]')) setTimeout(openFromAddress); });
  window.addEventListener('hashchange', openFromAddress);
  openFromAddress();
}
