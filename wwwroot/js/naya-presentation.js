(() => {
    const panel = document.querySelector("[data-naya-presentation]");
    if (!panel) return;

    const caption = panel.querySelector("[data-naya-caption]");
    const state = panel.querySelector("[data-naya-state]");
    const progress = panel.querySelector("[data-naya-progress]");
    const progressBar = panel.querySelector('[role="progressbar"]');
    const startButton = panel.querySelector("[data-naya-start]");
    const stopButton = panel.querySelector("[data-naya-stop]");
    const languageButtons = Array.from(panel.querySelectorAll("[data-naya-language]"));
    const languageLabel = panel.querySelector("[data-naya-language-label]");
    const languageGroup = panel.querySelector("[data-naya-language-group]");
    const kicker = panel.querySelector("[data-naya-kicker]");
    const title = panel.querySelector("[data-naya-title]");
    const canSpeak = "speechSynthesis" in window && "SpeechSynthesisUtterance" in window;

    const copy = {
        fr: {
            ready: "Prête",
            kicker: "IA NAYA · GUIDE VOCAL",
            title: "Elle présente l’application pour vous.",
            languageLabel: "Langue de Naya",
            instruction: "Appuyez une fois pour lancer la visite commentée de Fresh & Care.",
            start: "▶ Démarrer la présentation",
            running: "Présentation en cours…",
            replay: "↻ Recommencer la présentation",
            resume: "▶ Reprendre la présentation",
            stop: "Arrêter",
            finished: "Présentation terminée",
            stopped: "Présentation arrêtée",
            unavailable: "La voix n’est pas disponible sur cet appareil.",
            failed: "La présentation reste lisible à l’écran, mais la synthèse vocale de cet appareil n’est pas disponible.",
            step: (current, total) => `Étape ${current} sur ${total}`,
            stoppedMessage: "Vous pouvez reprendre depuis le début quand vous le souhaitez.",
            presentation: [
                "Bonjour, grand professeur. Je vais vous présenter Fresh & Care, mon application de gestion pour un pressing.",
                "Depuis la page d’accueil, l’administrateur ouvre l’espace de gestion, chaque employé entre avec son compte personnel et son rôle, et le client accède à son propre suivi.",
                "Le tableau de bord présente les clients, les tickets en cours, les vêtements prêts, les montants dus et la caisse. L’identifiant permanent du client rassemble tout son historique.",
                "À chaque dépôt, l’accueil crée un ticket et détaille les vêtements. L’atelier suit chaque article pendant le lavage, la finition et le contrôle qualité, jusqu’au retrait.",
                "Les employés peuvent attribuer les missions de collecte et de livraison, enregistrer leur progression et signaler un incident ou une réclamation.",
                "La caisse enregistre les paiements et les reçus. Les rapports présentent les encaissements et la clôture quotidienne.",
                "La messagerie regroupe les échanges. Les messages WhatsApp s’ouvrent en brouillon à relire. Les e-mails utilisent les paramètres SMTP de l’espace messagerie et affichent l’adresse d’envoi configurée.",
                "Les responsables suivent le stock et ses alertes, ajustent la grille tarifaire et consultent le journal d’activité pour retrouver les opérations de l’équipe.",
                "Dans son espace personnel, le client consulte ses tickets, les vêtements prêts, les paiements et le solde de son compte.",
                "Naya explique chaque écran en français ou en anglais. Elle peut ouvrir l’enregistrement d’un client, remplir les coordonnées reconnues et attendre votre confirmation avant la sauvegarde.",
                "Fresh & Care suit chaque vêtement de son dépôt jusqu’à sa remise, avec des comptes attribués, un historique clair et une attention portée au client.",
                "Merci, grand professeur, pour votre attention !"
            ]
        },
        en: {
            ready: "Ready",
            kicker: "NAYA AI · VOICE GUIDE",
            title: "She presents the application for you.",
            languageLabel: "Naya’s language",
            instruction: "Press once to hear the guided presentation of Fresh & Care.",
            start: "▶ Start presentation",
            running: "Presentation in progress…",
            replay: "↻ Replay presentation",
            resume: "▶ Start again",
            stop: "Stop",
            finished: "Presentation complete",
            stopped: "Presentation stopped",
            unavailable: "Voice playback is unavailable on this device.",
            failed: "The presentation remains visible, but this device’s speech service is unavailable.",
            step: (current, total) => `Step ${current} of ${total}`,
            stoppedMessage: "You can restart the presentation whenever you like.",
            presentation: [
                "Good day, Professor. I’m going to present Fresh & Care, my laundry and dry-cleaning management application.",
                "From this welcome page, the administrator opens the management space, every employee signs in with a personal account and role, and customers access their own tracking portal.",
                "The dashboard shows customers, active tickets, ready garments, outstanding balances and cash. A permanent customer ID keeps the full history together.",
                "Reception creates a ticket for each drop-off and lists the garments. The workshop follows every item through washing, finishing and quality control until pickup.",
                "Employees can assign collection and delivery missions, update their progress and report an incident or customer complaint.",
                "The cashier records payments and receipts. Reports summarize payments and the daily closing.",
                "The inbox keeps conversations together. WhatsApp opens a draft for review. Email uses the SMTP settings in the inbox and shows the configured sender address.",
                "Managers can track supplies and reorder alerts, update the price list and consult the activity log to review team operations.",
                "In a personal portal, each customer can check tickets, ready garments, payments and account balance.",
                "Naya explains every screen in French or English. She can open customer registration, fill recognized details and wait for your confirmation before saving.",
                "Fresh & Care tracks garments from drop-off to collection with personal accounts, a clear history and attentive customer service.",
                "Thank you, Professor, for your attention!"
            ]
        }
    };

    let language = "fr";
    let runId = 0;
    let currentStep = 0;
    try {
        language = window.localStorage.getItem("freshcare.naya.language") === "en" ? "en" : "fr";
    } catch { }

    function selectedCopy() {
        return copy[language];
    }

    function setProgress(value) {
        progress.style.width = `${value}%`;
        progressBar.setAttribute("aria-valuenow", String(value));
    }

    function updateLanguage() {
        const words = selectedCopy();
        languageButtons.forEach(button => button.setAttribute("aria-pressed", String(button.dataset.nayaLanguage === language)));
        languageLabel.textContent = words.languageLabel;
        languageGroup.setAttribute("aria-label", words.languageLabel);
        kicker.textContent = words.kicker;
        title.textContent = words.title;
        state.textContent = words.ready;
        caption.textContent = words.instruction;
        startButton.textContent = words.start;
        stopButton.textContent = words.stop;
    }

    function finish() {
        panel.classList.remove("is-speaking");
        state.textContent = selectedCopy().finished;
        startButton.textContent = selectedCopy().replay;
        startButton.disabled = false;
        stopButton.disabled = true;
        setProgress(100);
    }

    function speakStep(id) {
        if (id !== runId) return;
        const lines = selectedCopy().presentation;
        if (currentStep >= lines.length) {
            finish();
            return;
        }

        const stepIndex = currentStep;
        const text = lines[stepIndex];
        currentStep += 1;
        caption.textContent = text;
        state.textContent = selectedCopy().step(stepIndex + 1, lines.length);
        setProgress(Math.round(stepIndex / lines.length * 100));

        const utterance = new SpeechSynthesisUtterance(text);
        utterance.lang = language === "fr" ? "fr-FR" : "en-US";
        utterance.rate = 0.94;
        utterance.pitch = 1.02;
        const prefix = language === "fr" ? "fr" : "en";
        const preferredVoice = window.speechSynthesis.getVoices().find(voice => voice.lang?.toLowerCase().startsWith(prefix));
        if (preferredVoice) utterance.voice = preferredVoice;
        utterance.onend = () => speakStep(id);
        utterance.onerror = event => {
            if (id !== runId || event.error === "canceled" || event.error === "interrupted") return;
            panel.classList.remove("is-speaking");
            state.textContent = selectedCopy().unavailable;
            caption.textContent = selectedCopy().failed;
            startButton.textContent = selectedCopy().resume;
            startButton.disabled = false;
            stopButton.disabled = true;
        };
        window.speechSynthesis.speak(utterance);
    }

    function startPresentation() {
        if (!canSpeak) {
            caption.textContent = selectedCopy().failed;
            state.textContent = selectedCopy().unavailable;
            return;
        }

        runId += 1;
        currentStep = 0;
        window.speechSynthesis.cancel();
        panel.classList.add("is-speaking");
        state.textContent = selectedCopy().running;
        startButton.textContent = selectedCopy().running;
        startButton.disabled = true;
        stopButton.textContent = selectedCopy().stop;
        stopButton.disabled = false;
        setProgress(0);
        speakStep(runId);
    }

    function changeLanguage(nextLanguage) {
        if (!copy[nextLanguage] || nextLanguage === language) return;
        const wasSpeaking = panel.classList.contains("is-speaking");
        runId += 1;
        if (canSpeak) window.speechSynthesis.cancel();
        panel.classList.remove("is-speaking");
        language = nextLanguage;
        try { window.localStorage.setItem("freshcare.naya.language", language); } catch { }
        updateLanguage();
        setProgress(0);
        if (wasSpeaking) startPresentation();
    }

    languageButtons.forEach(button => button.addEventListener("click", () => changeLanguage(button.dataset.nayaLanguage)));
    startButton.addEventListener("click", startPresentation);
    stopButton.addEventListener("click", () => {
        runId += 1;
        if (canSpeak) window.speechSynthesis.cancel();
        panel.classList.remove("is-speaking");
        state.textContent = selectedCopy().stopped;
        caption.textContent = selectedCopy().stoppedMessage;
        startButton.textContent = selectedCopy().resume;
        startButton.disabled = false;
        stopButton.disabled = true;
        setProgress(0);
    });

    updateLanguage();
})();
