using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

// The interface language; the choice is saved in lang.txt next to pets.txt.
// Portuguese and English come from the call itself, T(pt, en); the other languages from Table, keyed by the English text.
static class Lang
{
    public static readonly string[] Codes = { "pt", "en", "es", "fr", "de", "it" };
    public static readonly string[] Names = { "Português (BR)", "English", "Español", "Français", "Deutsch", "Italiano" };

    // es, fr, de, it
    public static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
    {
        { "Choose pet...", new[] { "Elegir mascota...", "Choisir un animal...", "Tier auswählen...", "Scegli animale..." } },
        { "Give a treat", new[] { "Dar un premio", "Donner une friandise", "Leckerli geben", "Dai uno snack" } },
        { "Throw a ball", new[] { "Lanzar una pelota", "Lancer une balle", "Ball werfen", "Lancia una palla" } },
        { "Quit", new[] { "Salir", "Quitter", "Beenden", "Esci" } },
        { "Desktop Animal is already running (icon next to the clock).", new[] { "Desktop Animal ya está abierto (icono junto al reloj).", "Desktop Animal est déjà ouvert (icône près de l'horloge).", "Desktop Animal läuft bereits (Symbol neben der Uhr).", "Desktop Animal è già aperto (icona vicino all'orologio)." } },
        { "Choose a pet", new[] { "Elegir una mascota", "Choisir un animal", "Tier auswählen", "Scegli un animale" } },
        { "Language:", new[] { "Idioma:", "Langue :", "Sprache:", "Lingua:" } },
        { "Animal:", new[] { "Animal:", "Animal :", "Tier:", "Animale:" } },
        { "Dog", new[] { "Perro", "Chien", "Hund", "Cane" } },
        { "Breed:", new[] { "Raza:", "Race :", "Rasse:", "Razza:" } },
        { "Color:", new[] { "Color:", "Couleur :", "Farbe:", "Colore:" } },
        { "Custom color", new[] { "Color personalizado", "Couleur personnalisée", "Eigene Farbe", "Colore personalizzato" } },
        { "Hex code:", new[] { "Código hex:", "Code hex :", "Hex-Code:", "Codice hex:" } },
        { "Hat:", new[] { "Sombrero:", "Chapeau :", "Hut:", "Cappello:" } },
        { "No hat", new[] { "Sin sombrero", "Sans chapeau", "Kein Hut", "Nessun cappello" } },
        { "Party hat", new[] { "Gorro de fiesta", "Chapeau de fête", "Partyhut", "Cappello da festa" } },
        { "Top hat", new[] { "Sombrero de copa", "Haut-de-forme", "Zylinder", "Cilindro" } },
        { "Crown", new[] { "Corona", "Couronne", "Krone", "Corona" } },
        { "Santa hat", new[] { "Gorro de Papá Noel", "Bonnet de Noël", "Weihnachtsmütze", "Cappello di Babbo Natale" } },
        { "Straw hat", new[] { "Sombrero de paja", "Chapeau de paille", "Strohhut", "Cappello di paglia" } },
        { "Name:", new[] { "Nombre:", "Nom :", "Name:", "Nome:" } },
        { "Put on desktop", new[] { "Poner en el escritorio", "Mettre sur le bureau", "Auf den Desktop", "Metti sul desktop" } },
        { "On the desktop now:", new[] { "En el escritorio ahora:", "Sur le bureau :", "Jetzt auf dem Desktop:", "Ora sul desktop:" } },
        { "Update selected", new[] { "Actualizar seleccionado", "Mettre à jour la sélection", "Auswahl aktualisieren", "Aggiorna selezione" } },
        { "Remove selected", new[] { "Quitar seleccionado", "Retirer la sélection", "Auswahl entfernen", "Rimuovi selezione" } },
        { "Pet limit reached ({0})", new[] { "Límite de mascotas alcanzado ({0})", "Limite d'animaux atteinte ({0})", "Tierlimit erreicht ({0})", "Limite di animali raggiunto ({0})" } },
        { "Fill the food bowl", new[] { "Llenar el plato de comida", "Remplir la gamelle de nourriture", "Futternapf füllen", "Riempi la ciotola del cibo" } },
        { "Fill the water bowl", new[] { "Llenar el plato de agua", "Remplir la gamelle d'eau", "Wassernapf füllen", "Riempi la ciotola dell'acqua" } },
        { "Put the bowls away", new[] { "Guardar los platos", "Ranger les gamelles", "Näpfe wegräumen", "Metti via le ciotole" } },
        // installer
        { "Remove Desktop Animal?", new[] { "¿Quitar Desktop Animal?", "Supprimer Desktop Animal ?", "Desktop Animal entfernen?", "Rimuovere Desktop Animal?" } },
        { "Desktop Animal was removed. Your pets were kept.", new[] { "Desktop Animal se quitó. Tus mascotas se conservaron.", "Desktop Animal a été supprimé. Vos animaux ont été conservés.", "Desktop Animal wurde entfernt. Deine Tiere bleiben erhalten.", "Desktop Animal è stato rimosso. I tuoi animali sono stati conservati." } },
        { "Desktop Animal is running. Close it (icon next to the clock, Quit) and try again.", new[] { "Desktop Animal está abierto. Ciérralo (icono junto al reloj, Salir) e inténtalo de nuevo.", "Desktop Animal est ouvert. Fermez-le (icône près de l'horloge, Quitter) et réessayez.", "Desktop Animal läuft. Beende es (Symbol neben der Uhr, Beenden) und versuche es erneut.", "Desktop Animal è aperto. Chiudilo (icona vicino all'orologio, Esci) e riprova." } },
        { "Install Desktop Animal", new[] { "Instalar Desktop Animal", "Installer Desktop Animal", "Desktop Animal installieren", "Installa Desktop Animal" } },
        { "Little dogs that live on your desktop.", new[] { "Perritos que viven en tu escritorio.", "Des petits chiens qui vivent sur votre bureau.", "Kleine Hunde, die auf deinem Desktop leben.", "Cagnolini che vivono sul tuo desktop." } },
        { "Install to: ", new[] { "Instalar en: ", "Installer dans : ", "Installieren nach: ", "Installa in:" } },
        { "Desktop shortcut", new[] { "Acceso directo en el escritorio", "Raccourci sur le bureau", "Desktop-Verknüpfung", "Collegamento sul desktop" } },
        { "Start menu shortcut", new[] { "Acceso directo en el menú Inicio", "Raccourci dans le menu Démarrer", "Startmenü-Verknüpfung", "Collegamento nel menu Start" } },
        { "Start with Windows", new[] { "Iniciar con Windows", "Démarrer avec Windows", "Mit Windows starten", "Avvia con Windows" } },
        { "Open Desktop Animal when finished", new[] { "Abrir Desktop Animal al terminar", "Ouvrir Desktop Animal à la fin", "Desktop Animal nach der Installation öffnen", "Apri Desktop Animal alla fine" } },
        { "Install", new[] { "Instalar", "Installer", "Installieren", "Installa" } },
        { "Cancel", new[] { "Cancelar", "Annuler", "Abbrechen", "Annulla" } },
        { "Done! Find Desktop Animal in the Start menu.", new[] { "¡Listo! Busca Desktop Animal en el menú Inicio.", "Terminé ! Trouvez Desktop Animal dans le menu Démarrer.", "Fertig! Du findest Desktop Animal im Startmenü.", "Fatto! Trova Desktop Animal nel menu Start." } },
        // breeds and coats
        { "Shih Tzu", new[] { "Shih Tzu", "Shih Tzu", "Shih Tzu", "Shih Tzu" } },
        { "Pug", new[] { "Pug", "Carlin", "Mops", "Carlino" } },
        { "Golden Retriever", new[] { "Golden Retriever", "Golden Retriever", "Golden Retriever", "Golden Retriever" } },
        { "Corgi", new[] { "Corgi", "Corgi", "Corgi", "Corgi" } },
        { "Siberian Husky", new[] { "Husky siberiano", "Husky sibérien", "Sibirischer Husky", "Husky siberiano" } },
        { "French Bulldog", new[] { "Bulldog francés", "Bouledogue français", "Französische Bulldogge", "Bulldog francese" } },
        { "Yorkshire Terrier", new[] { "Yorkshire Terrier", "Yorkshire Terrier", "Yorkshire Terrier", "Yorkshire Terrier" } },
        { "English Bulldog", new[] { "Bulldog inglés", "Bulldog anglais", "Englische Bulldogge", "Bulldog inglese" } },
        { "German Shepherd", new[] { "Pastor alemán", "Berger allemand", "Deutscher Schäferhund", "Pastore tedesco" } },
        { "Shiba Inu", new[] { "Shiba Inu", "Shiba Inu", "Shiba Inu", "Shiba Inu" } },
        { "Pit Bull", new[] { "Pit Bull", "Pit-bull", "Pitbull", "Pitbull" } },
        { "Beagle", new[] { "Beagle", "Beagle", "Beagle", "Beagle" } },
        { "Miniature Pinscher", new[] { "Pinscher miniatura", "Pinscher nain", "Zwergpinscher", "Pinscher nano" } },
        { "Chihuahua", new[] { "Chihuahua", "Chihuahua", "Chihuahua", "Chihuahua" } },
        { "Chow Chow", new[] { "Chow Chow", "Chow-chow", "Chow-Chow", "Chow Chow" } },
        { "Labrador Retriever", new[] { "Labrador retriever", "Labrador retriever", "Labrador Retriever", "Labrador retriever" } },
        { "Rottweiler", new[] { "Rottweiler", "Rottweiler", "Rottweiler", "Rottweiler" } },
        { "Caramel Mutt", new[] { "Mestizo caramelo", "Bâtard caramel", "Karamell-Mischling", "Meticcio caramello" } },
        { "Dachshund", new[] { "Teckel", "Teckel", "Dackel", "Bassotto" } },
        { "Black", new[] { "Negro", "Noir", "Schwarz", "Nero" } },
        { "Black & gold", new[] { "Negro y dorado", "Noir et doré", "Schwarz-Gold", "Nero e oro" } },
        { "Black & mahogany", new[] { "Negro y caoba", "Noir et acajou", "Schwarz-Mahagoni", "Nero e mogano" } },
        { "Black & red", new[] { "Negro y rojo", "Noir et rouge", "Schwarz-Rot", "Nero e rosso" } },
        { "Black & tan", new[] { "Negro y fuego", "Noir et feu", "Schwarz-Loh", "Nero focato" } },
        { "Black & white", new[] { "Negro y blanco", "Noir et blanc", "Schwarz-Weiß", "Nero e bianco" } },
        { "Blue & gold", new[] { "Azul y dorado", "Bleu et doré", "Blau-Gold", "Blu e oro" } },
        { "Blue & tan", new[] { "Azul y fuego", "Bleu et feu", "Blau-Loh", "Blu focato" } },
        { "Blue (grey)", new[] { "Azul (gris)", "Bleu (gris)", "Blau (grau)", "Blu (grigio)" } },
        { "Brown & white", new[] { "Marrón y blanco", "Marron et blanc", "Braun-Weiß", "Marrone e bianco" } },
        { "Caramel", new[] { "Caramelo", "Caramel", "Karamell", "Caramello" } },
        { "Chocolate", new[] { "Chocolate", "Chocolat", "Schokolade", "Cioccolato" } },
        { "Chocolate & tan", new[] { "Chocolate y fuego", "Chocolat et feu", "Schokolade-Loh", "Cioccolato focato" } },
        { "Cinnamon", new[] { "Canela", "Cannelle", "Zimt", "Cannella" } },
        { "Cream", new[] { "Crema", "Crème", "Creme", "Crema" } },
        { "Dark caramel", new[] { "Caramelo oscuro", "Caramel foncé", "Dunkles Karamell", "Caramello scuro" } },
        { "Default", new[] { "Predeterminado", "Par défaut", "Standard", "Predefinito" } },
        { "Fawn", new[] { "Leonado", "Fauve", "Falb", "Fulvo" } },
        { "Fawn & white", new[] { "Leonado y blanco", "Fauve et blanc", "Falb-Weiß", "Fulvo e bianco" } },
        { "Fox red", new[] { "Rojo zorro", "Rouge renard", "Fuchsrot", "Rosso volpe" } },
        { "Gold & white", new[] { "Dorado y blanco", "Doré et blanc", "Gold-Weiß", "Oro e bianco" } },
        { "Golden", new[] { "Dorado", "Doré", "Goldfarben", "Dorato" } },
        { "Grey & white", new[] { "Gris y blanco", "Gris et blanc", "Grau-Weiß", "Grigio e bianco" } },
        { "Light caramel", new[] { "Caramelo claro", "Caramel clair", "Helles Karamell", "Caramello chiaro" } },
        { "Light tricolor", new[] { "Tricolor claro", "Tricolore clair", "Helles Dreifarbig", "Tricolore chiaro" } },
        { "Liver & white", new[] { "Hígado y blanco", "Foie et blanc", "Leberbraun-Weiß", "Fegato e bianco" } },
        { "Red", new[] { "Rojo", "Roux", "Rot", "Rosso" } },
        { "Red & white", new[] { "Rojo y blanco", "Roux et blanc", "Rot-Weiß", "Rosso e bianco" } },
        { "Red golden", new[] { "Dorado rojizo", "Doré roux", "Rotgolden", "Dorato rossiccio" } },
        { "Red tricolor", new[] { "Tricolor rojo", "Tricolore roux", "Rot-Dreifarbig", "Tricolore rosso" } },
        { "Sable", new[] { "Sable", "Sable", "Zobel", "Sable" } },
        { "Sesame", new[] { "Sésamo", "Sésame", "Sesam", "Sesamo" } },
        { "Silver", new[] { "Plateado", "Argent", "Silber", "Argento" } },
        { "Tan", new[] { "Fuego", "Feu", "Loh", "Focato" } },
        { "Tan & white", new[] { "Fuego y blanco", "Feu et blanc", "Loh-Weiß", "Focato e bianco" } },
        { "Tricolor", new[] { "Tricolor", "Tricolore", "Dreifarbig", "Tricolore" } },
        { "White", new[] { "Blanco", "Blanc", "Weiß", "Bianco" } },
        { "Yellow", new[] { "Amarillo", "Jaune", "Gelb", "Giallo" } },
    };

    public static string Code = Read();

    public static string T(string pt, string en)
    {
        if (Code == "pt") return pt;
        string[] row;
        int i = Array.IndexOf(Codes, Code) - 2;
        if (i >= 0 && Table.TryGetValue(en, out row) && i < row.Length && row[i].Length > 0) return row[i];
        return en;
    }

    static string FilePath { get { return Path.Combine(PetFile.Folder, "lang.txt"); } }

    static string Read()
    {
        if (File.Exists(FilePath))
        {
            var saved = File.ReadAllText(FilePath).Trim();
            if (Array.IndexOf(Codes, saved) >= 0) return saved;
        }
        var system = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return Array.IndexOf(Codes, system) >= 0 ? system : "en";
    }

    // changes the language without saving it
    public static void Set(string code)
    {
        if (Array.IndexOf(Codes, code) >= 0) Code = code;
    }

    public static void Choose(string code)
    {
        Set(code);
        Directory.CreateDirectory(PetFile.Folder);
        File.WriteAllText(FilePath, Code);
    }
}
