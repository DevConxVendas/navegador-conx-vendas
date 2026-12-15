// Ícones e funções comuns às telas do Navegador Conx Vendas
(function(){
  window.VERSAO = window.VERSAO_APP || '1.1.0';
  const sv = d => '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' + d + '</svg>';
  window.ICONES = {
    inicio:   sv('<rect x="3.5" y="3.5" width="7" height="7" rx="2"/><rect x="13.5" y="3.5" width="7" height="7" rx="2"/><rect x="3.5" y="13.5" width="7" height="7" rx="2"/><rect x="13.5" y="13.5" width="7" height="7" rx="2"/>'),
    casa:     sv('<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V20a1 1 0 0 0 1 1h4v-6h4v6h4a1 1 0 0 0 1-1V9.5"/>'),
    nuvem:    sv('<path d="M7 18h10.5a4 4 0 0 0 .6-7.96A6 6 0 0 0 6.3 9.1 4.5 4.5 0 0 0 7 18z"/>'),
    pessoas:  sv('<circle cx="9" cy="8" r="3.5"/><path d="M2.5 20c.6-3.6 3.3-5.5 6.5-5.5s5.9 1.9 6.5 5.5"/><path d="M16 4.8a3.5 3.5 0 0 1 0 6.4"/><path d="M18 14.8c2 .6 3.2 2.3 3.5 5.2"/>'),
    play:     sv('<rect x="2.5" y="4.5" width="19" height="15" rx="3"/><path d="M10 9v6l5-3z" fill="currentColor"/>'),
    conversa: sv('<path d="M20.5 11.5a8.5 8.5 0 0 1-12.4 7.6L3.5 20.5l1.4-4.4A8.5 8.5 0 1 1 20.5 11.5z"/><path d="M8.5 11.5h.01M12 11.5h.01M15.5 11.5h.01" stroke-width="2.6"/>'),
    calculadora: sv('<rect x="5" y="2.5" width="14" height="19" rx="2.5"/><rect x="8" y="5.5" width="8" height="4" rx="1"/><path d="M8.5 13h.01M12 13h.01M15.5 13h.01M8.5 16.5h.01M12 16.5h.01M15.5 16.5h.01"/>'),
    pasta:    sv('<path d="M3 7.5A2.5 2.5 0 0 1 5.5 5H9l2 2.5h7.5A2.5 2.5 0 0 1 21 10v7.5a2.5 2.5 0 0 1-2.5 2.5h-13A2.5 2.5 0 0 1 3 17.5z"/>'),
    arquivo:  sv('<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5"/>'),
    pdf:      sv('<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5"/><path d="M8.5 15.5h7M8.5 12.5h7"/>'),
    imagem:   sv('<rect x="3" y="4" width="18" height="16" rx="2.5"/><circle cx="9" cy="10" r="1.8"/><path d="m21 16-5-5-9 9"/>'),
    ajuda:    sv('<circle cx="12" cy="12" r="9"/><path d="M9.6 9.3a2.5 2.5 0 0 1 4.8.9c0 1.7-2.4 2.2-2.4 3.6"/><path d="M12 17h.01" stroke-width="2.6"/>'),
    trocar:   sv('<path d="M16 3l4 4-4 4"/><path d="M20 7H9a5 5 0 0 0-5 5"/><path d="M8 21l-4-4 4-4"/><path d="M4 17h11a5 5 0 0 0 5-5"/>'),
    voltar:   sv('<path d="M19 12H5M11 6l-6 6 6 6"/>'),
    atualizar:sv('<path d="M20 11a8 8 0 1 0-2.3 5.7"/><path d="M20 4v7h-7"/>'),
    globo:    sv('<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a14 14 0 0 1 0 18M12 3a14 14 0 0 0 0 18"/>'),
    fechar:   sv('<path d="M6 6l12 12M18 6 6 18"/>'),
    seta:     sv('<path d="M5 12h14M13 6l6 6-6 6"/>'),
    sino:     sv('<path d="M6 9a6 6 0 0 1 12 0c0 6 2.5 7.5 2.5 7.5h-17S6 15 6 9z"/><path d="M10 20a2.2 2.2 0 0 0 4 0"/>'),
    lista:    sv('<path d="M9 6h11M9 12h11M9 18h11"/><circle cx="4.5" cy="6" r="1.2" fill="currentColor"/><circle cx="4.5" cy="12" r="1.2" fill="currentColor"/><circle cx="4.5" cy="18" r="1.2" fill="currentColor"/>'),
    documento:sv('<path d="M14 3H7a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h10a2 2 0 0 0 2-2V8z"/><path d="M14 3v5h5M9 13h6M9 17h6"/>'),
    calculadora:sv('<rect x="5" y="3" width="14" height="18" rx="2.5"/><path d="M8.5 7h7"/><path d="M9 12h.01M12 12h.01M15 12h.01M9 15.5h.01M12 15.5h.01M15 15.5h.01M9 19h.01M12 19h.01" stroke-width="2.4"/>'),
    grafico:  sv('<path d="M4 20V4M4 20h16"/><path d="M8 16v-4M12 16V8M16 16v-6"/>'),
    calendario:sv('<rect x="3.5" y="5" width="17" height="15.5" rx="2.5"/><path d="M3.5 10h17M8 3v4M16 3v4"/>'),
    mapa:     sv('<path d="M12 21s-6.5-5.6-6.5-11a6.5 6.5 0 0 1 13 0c0 5.4-6.5 11-6.5 11z"/><circle cx="12" cy="10" r="2.4"/>'),
    estrela:  sv('<path d="m12 3.5 2.6 5.3 5.9.9-4.3 4.1 1 5.8L12 16.9l-5.2 2.7 1-5.8-4.3-4.1 5.9-.9z"/>'),
    chave:    sv('<circle cx="8" cy="15" r="4"/><path d="m11 12 8.5-8.5M16 7l2.5 2.5M14 9l2 2"/>'),
    mais:     sv('<path d="M12 5v14M5 12h14"/>'),
    avancar:  sv('<path d="M5 12h14M13 6l6 6-6 6"/>'),
    abrir:    sv('<path d="M14 4h6v6"/><path d="M20 4 11 13"/><path d="M18 14v4.5a1.5 1.5 0 0 1-1.5 1.5h-11A1.5 1.5 0 0 1 4 18.5v-11A1.5 1.5 0 0 1 5.5 6H10"/>')
  };

  window.esc = s => String(s == null ? '' : s).replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));

  window.iniciais = n => {
    const p = String(n||'').split(' ').filter(x => x && !/^(da|de|do|das|dos|e)$/i.test(x));
    return (((p[0]||'')[0]||'') + (p.length > 1 ? p[p.length-1][0] : '')).toUpperCase() || '?';
  };

  // envia um pedido para o aplicativo (fora do aplicativo, só registra no console)
  window.enviar = msg => {
    if (window.chrome && chrome.webview) chrome.webview.postMessage(msg);
    else console.log('[portal]', JSON.stringify(msg));
  };
  window.aoReceber = fn => {
    if (window.chrome && chrome.webview) chrome.webview.addEventListener('message', ev => fn(ev.data));
  };

  window.relogio = (idHora, idData) => {
    const f = () => {
      const agora = new Date();
      const h = document.getElementById(idHora), d = document.getElementById(idData);
      if (h) h.textContent = agora.toLocaleTimeString('pt-BR',{hour:'2-digit',minute:'2-digit'});
      if (d) { const t = agora.toLocaleDateString('pt-BR',{weekday:'long',day:'numeric',month:'long'}); d.textContent = t.charAt(0).toUpperCase() + t.slice(1); }
    };
    f(); setInterval(f, 15000);
  };

  window.nomeDaUrl = () => (new URLSearchParams(location.search).get('nome') || '')
    .replace(/[^\p{L} '\-]/gu,'').trim().slice(0,40);

  // configuração do escritório: o aplicativo injeta window.CONFIG antes da página carregar
  window.CFG = () => window.CONFIG || { sistemas: [], avisos: [], whatsappSuporte: '', mensagemAjuda: '' };
  // sistemas em ordem: cada principal seguido dos que ficam abaixo dele
  window.sistemasOrdenados = () => {
    const todos = (CFG().sistemas || []);
    const r = [];
    todos.filter(s => !s.pai).forEach(p => { r.push(p); todos.filter(s => s.pai === p.id).forEach(f => r.push(f)); });
    return r;
  };
})();
