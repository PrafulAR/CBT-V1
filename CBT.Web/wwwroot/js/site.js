// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(() => {
  // Global 2nd-level confirmation for risky POSTs.
  // Usage: add `data-confirm="Your message"` to a <form> (recommended) or <button>.
  const getConfirmMessage = (el) => {
    if (!el) return null;
    return el.getAttribute("data-confirm") || el.dataset?.confirm || null;
  };

  document.addEventListener(
    "submit",
    (e) => {
      const form = e.target;
      if (!(form instanceof HTMLFormElement)) return;

      const msg = getConfirmMessage(form);
      if (!msg) return;

      const ok = window.confirm(msg);
      if (!ok) {
        e.preventDefault();
        e.stopPropagation();
      }
    },
    true
  );

  document.addEventListener(
    "click",
    (e) => {
      const btn = e.target instanceof Element ? e.target.closest("[data-confirm]") : null;
      if (!btn) return;
      if (btn instanceof HTMLFormElement) return; // submit handler covers this

      const msg = getConfirmMessage(btn);
      if (!msg) return;

      // If a confirm is placed on a button/link, confirm here.
      // For submit buttons inside forms this is a fallback; submit handler will also run.
      const ok = window.confirm(msg);
      if (!ok) {
        e.preventDefault();
        e.stopPropagation();
      }
    },
    true
  );
})();
