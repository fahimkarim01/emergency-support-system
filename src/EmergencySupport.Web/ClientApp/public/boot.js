(function () {
  try {
    document.documentElement.lang = localStorage.getItem("ess.lang") === "en" ? "en" : "bn";
  } catch (e) {}
})();
