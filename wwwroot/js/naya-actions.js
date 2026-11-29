(() => {
    const guide = document.querySelector("[data-naya-guide]");
    if (!guide) return;

    const input = guide.querySelector("[data-naya-command]");
    const run = guide.querySelector("[data-naya-run]");
    const listen = guide.querySelector("[data-naya-listen]");
    const status = guide.querySelector("[data-naya-guide-status]");
    const form = document.querySelector("[data-naya-client-form]");
    const language = (() => {
        try { return localStorage.getItem("freshcare.naya.language") === "en" ? "en" : "fr"; }
        catch { return "fr"; }
    })();
    const words = language === "en" ? {
        label: "Give Naya a command", placeholder: "e.g. register a customer…", run: "Go", listening: "Listening… speak now.",
        noSpeech: "Voice input is not available here. Type your request instead.", stopped: "Voice input stopped.",
        help: "I can open customer registration, fill it from a request, and prepare a WhatsApp or email draft. Say ‘register a customer’, then give first name, last name and phone. Review the details before saving.",
        opened: "Customer registration is open. Add the customer details, then say ‘confirm registration’ or use the save button.",
        filled: "I filled the customer details I could recognize. Please review them and complete any missing required fields.",
        missing: "Please provide the customer’s first name, last name and phone number. You can say them like: first name: Amina, last name: Bello, phone: 6…",
        confirm: "Please review the customer details before I save them.", saved: "Customer saved. I prepared the next steps. Review the WhatsApp or email draft before sending.",
        noWhatsApp: "Open a customer record with a WhatsApp number first.", noEmail: "Open a customer record with an email address first.",
        emailDraft: "Opening the email draft. Review the sender and message before sending.", whatsappDraft: "Opening the WhatsApp draft. Review it and press Send in WhatsApp when ready.",
        order: "Opening new drop-off registration.", inbox: "Opening customer messages.", unknown: "I can register a customer, open a new drop-off, open messages, or prepare a customer’s WhatsApp or email draft."
    } : {
        label: "Donnez une commande à Naya", placeholder: "Ex. enregistrer un client…", run: "Faire", listening: "J’écoute… parlez maintenant.",
        noSpeech: "La commande vocale n’est pas disponible ici. Saisissez votre demande.", stopped: "Écoute arrêtée.",
        help: "Je peux ouvrir l’enregistrement client, remplir les informations données puis préparer un brouillon WhatsApp ou e-mail. Dites « enregistrer un client », puis indiquez son prénom, nom et téléphone. Vérifiez les informations avant l’enregistrement.",
        opened: "L’enregistrement du client est ouvert. Renseignez les informations, puis dites « confirme l’enregistrement » ou utilisez le bouton Enregistrer.",
        filled: "J’ai rempli les informations client que j’ai reconnues. Vérifiez-les et complétez les champs obligatoires manquants.",
        missing: "Indiquez le prénom, le nom et le téléphone du client. Exemple : prénom : Amina, nom : Bello, téléphone : 6…",
        confirm: "Vérifiez la fiche client avant que je l’enregistre.", saved: "Le client est enregistré. J’ai préparé les suites. Vérifiez le brouillon WhatsApp ou e-mail avant l’envoi.",
        noWhatsApp: "Ouvrez d’abord une fiche client avec un numéro WhatsApp.", noEmail: "Ouvrez d’abord une fiche client avec une adresse e-mail.",
        emailDraft: "J’ouvre le brouillon e-mail. Vérifiez l’expéditeur et le message avant l’envoi.", whatsappDraft: "J’ouvre le brouillon WhatsApp. Relisez-le puis appuyez sur Envoyer dans WhatsApp.",
        order: "J’ouvre l’enregistrement d’un nouveau dépôt.", inbox: "J’ouvre la messagerie client.", unknown: "Je peux enregistrer un client, ouvrir un nouveau dépôt ou la messagerie, puis préparer un brouillon WhatsApp ou e-mail pour une fiche client."
    };

    const normalize = value => value.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
    const say = message => {
        status.textContent = message;
        if ("speechSynthesis" in window && "SpeechSynthesisUtterance" in window) {
            window.speechSynthesis.cancel();
            const utterance = new SpeechSynthesisUtterance(message);
            utterance.lang = language === "en" ? "en-US" : "fr-FR";
            utterance.rate = 0.97;
            window.speechSynthesis.speak(utterance);
        }
    };
    const openGuide = () => {
        const panel = guide.querySelector("[data-naya-guide-panel]");
        if (panel?.hidden) guide.querySelector("[data-naya-guide-toggle]")?.click();
    };
    const navigate = url => { if (url) window.location.assign(url); };

    guide.querySelector("[data-naya-command-label]").textContent = words.label;
    input.placeholder = words.placeholder;
    run.textContent = words.run;

    const customerDetails = command => {
        const values = {};
        const aliases = {
            FirstName: /^(?:first name|prénom|prenom)(?:\s+est)?\s*[:=]?\s*(.+)$/i,
            LastName: /^(?:last name|nom|surname)(?:\s+est)?\s*[:=]?\s*(.+)$/i,
            Phone: /^(?:phone|téléphone|telephone|tel)(?:\s+est)?\s*[:=]?\s*(.+)$/i,
            WhatsApp: /^(?:whatsapp|whats app)(?:\s+est)?\s*[:=]?\s*(.+)$/i,
            Email: /^(?:e-?mail|courriel)(?:\s+est)?\s*[:=]?\s*(.+)$/i,
            Address: /^(?:address|adresse)(?:\s+est)?\s*[:=]?\s*(.+)$/i
        };
        for (const part of command.split(/[;,\n]/)) {
            const piece = part.trim();
            for (const [field, pattern] of Object.entries(aliases)) {
                const match = piece.match(pattern);
                if (match) values[field] = match[1].trim().replace(/[.!?]+$/, "");
            }
        }
        return values;
    };

    const isCreatePage = () => location.pathname.toLowerCase().includes("/clients/create");
    const createClient = command => {
        const details = customerDetails(command);
        try { sessionStorage.setItem("freshcare.naya.pendingClient", JSON.stringify(details)); } catch { }
        say(Object.keys(details).length ? words.filled : words.opened);
        navigate(guide.dataset.clientCreateUrl);
    };

    const fillClientForm = () => {
        if (!form) return;
        let details = {};
        try { details = JSON.parse(sessionStorage.getItem("freshcare.naya.pendingClient") || "{}"); } catch { }
        for (const [name, value] of Object.entries(details)) {
            const field = form.querySelector(`[name="${name}"]`);
            if (field && value) {
                field.value = value;
                field.dispatchEvent(new Event("input", { bubbles: true }));
                field.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }
        if (Object.keys(details).length) {
            openGuide();
            say(words.filled);
        }
    };

    const confirmClient = () => {
        if (!form) { say(words.opened); return; }
        const required = ["FirstName", "LastName", "Phone"];
        const missing = required.filter(name => !form.querySelector(`[name="${name}"]`)?.value.trim());
        if (missing.length || !form.reportValidity()) { say(words.missing); return; }
        say(words.confirm);
        form.requestSubmit();
    };

    const applyClientDetails = details => {
        if (!form || Object.keys(details).length === 0) return false;
        let existing = {};
        try { existing = JSON.parse(sessionStorage.getItem("freshcare.naya.pendingClient") || "{}"); } catch { }
        for (const [name, value] of Object.entries(details)) {
            const field = form.querySelector(`[name="${name}"]`);
            if (field && value) {
                field.value = value;
                field.dispatchEvent(new Event("input", { bubbles: true }));
                field.dispatchEvent(new Event("change", { bubbles: true }));
                existing[name] = value;
            }
        }
        try { sessionStorage.setItem("freshcare.naya.pendingClient", JSON.stringify(existing)); } catch { }
        return true;
    };

    const runCommand = raw => {
        const command = normalize(raw.trim());
        if (!command) { say(words.help); return; }
        const isConfirm = /\b(confirme|confirmer|valide|valider|confirm|approve|save now)\b/.test(command);
        if (isCreatePage() && isConfirm) { confirmClient(); return; }
        if (isCreatePage() && applyClientDetails(customerDetails(raw))) { say(words.filled); return; }
        if (/\b(enregistrer|enregistre|creer|cree|ajouter|ajoute|register|create|add)\b.{0,35}\b(client|fiche|customer)\b|\b(client|customer)\b.{0,30}\b(enregistrer|creer|ajouter|register|create)\b/.test(command)) {
            if (isCreatePage()) {
                const details = customerDetails(raw);
                applyClientDetails(details);
                say(Object.keys(details).length ? words.filled : words.opened);
            } else createClient(raw);
            return;
        }
        if (/\b(depot|commande|ticket|drop-off|new order)\b/.test(command) && /\b(nouveau|nouvelle|creer|enregistrer|ouvre|open|new)\b/.test(command)) { say(words.order); navigate(guide.dataset.orderCreateUrl); return; }
        if (/\b(client|clients|customer|customers)\b/.test(command) && /\b(ouvre|ouvrir|montre|affiche|open|show|liste|list)\b/.test(command)) { navigate(guide.dataset.clientIndexUrl); return; }
        if (/\b(messagerie|messages|communication|inbox|messages)\b/.test(command) && /\b(ouvre|ouvrir|montre|affiche|open|show)\b/.test(command)) { say(words.inbox); navigate(guide.dataset.communicationsUrl); return; }
        if (/\b(whatsapp|whats app)\b/.test(command) && /\b(envoie|envoyer|prepare|preparer|ouvre|ouvrir|send|draft)\b/.test(command)) {
            const link = document.querySelector("[data-naya-whatsapp], [data-naya-contact-whatsapp]");
            if (link) { say(words.whatsappDraft); navigate(link.href); } else say(words.noWhatsApp);
            return;
        }
        if (/\b(e-?mail|courriel|email)\b/.test(command) && /\b(envoie|envoyer|prepare|preparer|ouvre|ouvrir|send|draft)\b/.test(command)) {
            const link = document.querySelector("[data-naya-email]");
            if (link) { say(words.emailDraft); navigate(link.href); } else say(words.noEmail);
            return;
        }
        if (/\b(aide|aide-moi|help|que peux-tu faire)\b/.test(command)) { say(words.help); return; }
        say(words.unknown);
    };

    run.addEventListener("click", () => runCommand(input.value));
    input.addEventListener("keydown", event => {
        if (event.key === "Enter") { event.preventDefault(); runCommand(input.value); }
    });

    const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (!Recognition) {
        listen.addEventListener("click", () => say(words.noSpeech));
    } else {
        const recognition = new Recognition();
        recognition.lang = language === "en" ? "en-US" : "fr-FR";
        recognition.interimResults = false;
        recognition.maxAlternatives = 1;
        listen.addEventListener("click", () => {
            try { recognition.start(); listen.disabled = true; status.textContent = words.listening; }
            catch { say(words.noSpeech); }
        });
        recognition.onresult = event => {
            input.value = event.results[0][0].transcript;
            runCommand(input.value);
        };
        recognition.onerror = () => say(words.noSpeech);
        recognition.onend = () => { listen.disabled = false; };
    }

    fillClientForm();

    const created = document.querySelector("[data-naya-client-created]");
    if (created) {
        try { sessionStorage.removeItem("freshcare.naya.pendingClient"); } catch { }
        openGuide();
        const firstName = created.dataset.nayaClientCreated || "";
        const clientId = created.dataset.nayaClientId || "";
        say(language === "en"
            ? `Customer ${firstName} saved with customer ID ${clientId}. The WhatsApp and email drafts are ready for your review.`
            : `La fiche de ${firstName} est enregistrée sous l’identifiant client ${clientId}. Les brouillons WhatsApp et e-mail sont prêts à être vérifiés.`);
    }
})();
