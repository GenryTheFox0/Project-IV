using System;
using System.Collections.Generic;
using System.Globalization;

internal static class SetupLanguage {
    public static readonly string[] Codes={"ru","en","de","es","fr","pt-BR"};
    public static readonly string[] Labels={"Русский","English","Deutsch","Español","Français","Português (BR)"};
    public static int Selected=Initial();
    public static string Code {get{return Codes[Selected];}}
    static int Initial(){
        string lang=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        int n=Array.FindIndex(Codes,x=>x.StartsWith(lang,StringComparison.OrdinalIgnoreCase));
        return n<0?1:n;
    }
    static readonly Dictionary<string,string[]> Lines=new Dictionary<string,string[]>{
        {"GTA VI\nON WINDOWS",new[]{"GTA VI\nAUF WINDOWS","GTA VI\nEN WINDOWS","GTA VI\nSUR WINDOWS","GTA VI\nNO WINDOWS"}},
        {"CANCEL",new[]{"ABBRECHEN","CANCELAR","ANNULER","CANCELAR"}},
        {"EXIT",new[]{"BEENDEN","SALIR","QUITTER","SAIR"}},
        {"FOLDER",new[]{"ORDNER","CARPETA","DOSSIER","PASTA"}},
        {"SETUP",new[]{"OPTIONEN","AJUSTES","OPTIONS","OPÇÕES"}},
        {"INSTALL",new[]{"INSTALLIEREN","INSTALAR","INSTALLER","INSTALAR"}},
        {"DONE",new[]{"FERTIG","LISTO","TERMINÉ","PRONTO"}},
        {"INSTALL PROJECT IV",new[]{"PROJECT IV INSTALLIEREN","INSTALAR PROJECT IV","INSTALLER PROJECT IV","INSTALAR PROJECT IV"}},
        {"Choose an install folder. You can drop your Xbox folder onto this window.",new[]{"Wähle einen Zielordner. Ziehe deinen Xbox-Ordner bei Bedarf ins Fenster.","Elige el destino. Puedes arrastrar aquí la carpeta de Xbox.","Choisissez la destination. Glissez ici le dossier Xbox si vous le souhaitez.","Escolha o destino. Você pode arrastar a pasta do Xbox para cá."}},
        {"YOUR GAME COPY",new[]{"DEIN SPIEL","TU JUEGO","VOTRE JEU","SEU JOGO"}},
        {"WHERE TO INSTALL",new[]{"ZIELORDNER","DESTINO","DESTINATION","DESTINO"}},
        {"PROJECT IV PACKAGE",new[]{"PROJECT IV-PAKET","PAQUETE PROJECT IV","ARCHIVE PROJECT IV","PACOTE PROJECT IV"}},
        {"AFTER SETUP",new[]{"NACH DER INSTALLATION","AL FINALIZAR","APRÈS INSTALLATION","APÓS INSTALAR"}},
        {"Xbox Series folder",new[]{"Xbox Series-Ordner","Carpeta de Xbox Series","Dossier Xbox Series","Pasta do Xbox Series"}},
        {"Installation folder",new[]{"Zielordner","Carpeta de instalación","Dossier d’installation","Pasta de instalação"}},
        {"CHOOSE ZIP",new[]{"ZIP WÄHLEN","ELEGIR ZIP","CHOISIR ZIP","ESCOLHER ZIP"}},
        {"ONLINE",new[]{"ONLINE","EN LÍNEA","EN LIGNE","ON-LINE"}},
        {"Create a desktop shortcut",new[]{"Desktopverknüpfung erstellen","Crear acceso en el escritorio","Créer un raccourci sur le bureau","Criar atalho na área de trabalho"}},
        {"Open the launcher",new[]{"Launcher öffnen","Abrir el lanzador","Ouvrir le lanceur","Abrir o iniciador"}},
        {"Use the unpacked Xbox Series 1.0.2.1 folder as your game source.",new[]{"Verwende den entpackten Spielordner von Xbox Series 1.0.2.1.","Usa la carpeta extraída de Xbox Series 1.0.2.1.","Utilisez le dossier extrait de la version Xbox Series 1.0.2.1.","Use a pasta extraída da versão Xbox Series 1.0.2.1."}},
        {"BROWSE",new[]{"WÄHLEN","BUSCAR","PARCOURIR","BUSCAR"}},
        {"From GitHub · ",new[]{"GitHub · ","Desde GitHub · ","Sur GitHub · ","Do GitHub · "}},
        {"Offline ZIP · ",new[]{"Lokale ZIP · ","ZIP local · ","ZIP local · ","ZIP local · "}},
        {"SHA-256 check before extraction.",new[]{"SHA-256-Prüfung vor dem Entpacken.","Se verifica SHA-256 antes de extraer.","Vérification SHA-256 avant extraction.","Verificação SHA-256 antes da extração."}},
        {"Required ",new[]{"Benötigt ","Se necesitan ","Espace requis ","Necessário "}},
        {" · available ",new[]{" · frei "," · libres "," · disponible "," · livre "}},
        {"UPDATE",new[]{"AKTUALISIEREN","ACTUALIZAR","METTRE À JOUR","ATUALIZAR"}},
        {"Saves and settings carry over.",new[]{"Spielstände und Einstellungen bleiben erhalten.","Se conservan partidas y ajustes.","Les sauvegardes et réglages sont conservés.","Dados salvos e ajustes serão mantidos."}},
        {"You can select the Xbox folder in the launcher.",new[]{"Xbox-Ordner später im Launcher wählbar.","Puedes elegir la carpeta al iniciar.","Vous pouvez choisir le dossier plus tard.","Escolha a pasta depois no iniciador."}},
        {"Xbox Series folder found.",new[]{"Xbox Series-Ordner gefunden.","Carpeta de Xbox Series encontrada.","Dossier Xbox Series trouvé.","Pasta do Xbox Series encontrada."}},
        {"Project IV folder",new[]{"Project IV-Ordner","Carpeta de Project IV","Dossier Project IV","Pasta do Project IV"}},
        {"Your Xbox Series build folder",new[]{"Dein Xbox Series-Spielordner","Carpeta del juego de Xbox Series","Dossier du jeu Xbox Series","Pasta do jogo do Xbox Series"}},
        {" The desktop shortcut could not be created.",new[]{" Desktopverknüpfung nicht erstellt."," No se pudo crear el acceso directo."," Création du raccourci impossible."," Não foi possível criar o atalho."}},
        {"Canceled. A partial download can resume on the next attempt.",new[]{"Abgebrochen. Der Download kann fortgesetzt werden.","Cancelado. Puedes reanudar la descarga.","Annulation effectuée. Le téléchargement pourra reprendre.","Cancelado. É possível retomar o download."}},
        {"INSTALLATION",new[]{"INSTALLATION","INSTALACIÓN","INSTALLATION","INSTALAÇÃO"}},
        {"Preparing the package…",new[]{"Paket wird vorbereitet…","Preparando el paquete…","Préparation de l’archive…","Preparando o pacote…"}},
        {"INSTALLING",new[]{"INSTALLIERE","INSTALANDO","EN COURS","INSTALANDO"}},
        {"DOWNLOADING FROM GITHUB",new[]{"DOWNLOAD VON GITHUB","DESCARGANDO DE GITHUB","TÉLÉCHARGEMENT GITHUB","BAIXANDO DO GITHUB"}},
        {"SHA-256 VERIFICATION",new[]{"SHA-256-PRÜFUNG","VERIFICANDO SHA-256","CONTRÔLE SHA-256","VERIFICANDO SHA-256"}},
        {"EXTRACTING",new[]{"ENTPACKEN","EXTRAYENDO","EXTRACTION","EXTRAINDO"}},
        {"FINISHING SETUP",new[]{"ABSCHLUSS","FINALIZANDO","FINALISATION","FINALIZANDO"}},
        {"PROJECT IV IS READY",new[]{"PROJECT IV IST BEREIT","PROJECT IV LISTO","PROJECT IV EST PRÊT","PROJECT IV PRONTO"}},
        {"In the launcher, choose your game folder, language and input mode.",new[]{"Wähle Spielordner, Sprache und Eingabe im Launcher.","Elige la carpeta, el idioma y los controles en el lanzador.","Choisissez le dossier du jeu, la langue et les commandes dans le lanceur.","Escolha a pasta, o idioma e os controles no iniciador."}},
        {"PREVIOUS INSTALLATION",new[]{"VORIGE VERSION","VERSIÓN ANTERIOR","ANCIENNE VERSION","VERSÃO ANTERIOR"}},
        {"OPEN LAUNCHER",new[]{"LAUNCHER ÖFFNEN","ABRIR LANZADOR","OUVRIR LE LANCEUR","ABRIR INICIADOR"}},
        {" MiB",new[]{" MiB"," MiB"," Mio"," MiB"}},
        {"Choose a folder for Project IV on a drive.",new[]{"Wähle einen Ordner auf einem Laufwerk.","Elige una carpeta en una unidad.","Choisissez un dossier sur un disque.","Escolha uma pasta em uma unidade."}},
        {"Choose a separate folder for the Project IV program.",new[]{"Wähle für Project IV einen separaten Ordner.","Elige otra carpeta para Project IV.","Choisissez un dossier distinct pour Project IV.","Escolha uma pasta separada para o Project IV."}},
        {"Select the actual installation folder instead of its link.",new[]{"Wähle den echten Ordner statt einer Verknüpfung.","Elige la carpeta real en lugar del acceso directo.","Choisissez le dossier réel plutôt que son raccourci.","Escolha a pasta real em vez do atalho."}},
        {"Choose an empty folder or an existing Project IV installation.",new[]{"Wähle einen leeren Ordner oder eine vorhandene Installation.","Elige una carpeta vacía o una instalación existente.","Choisissez un dossier vide ou une installation existante.","Escolha uma pasta vazia ou uma instalação existente."}},
        {"There is not enough space to unpack the release.",new[]{"Zu wenig freier Speicherplatz.","No hay espacio suficiente para extraer los archivos.","Espace insuffisant pour extraire les fichiers.","Espaço insuficiente para extrair os arquivos."}},
        {"Choose the folder containing game_scarlett_master.exe and appdata0.rpf.",new[]{"Der Ordner muss game_scarlett_master.exe und appdata0.rpf enthalten.","La carpeta debe contener game_scarlett_master.exe y appdata0.rpf.","Le dossier doit contenir game_scarlett_master.exe et appdata0.rpf.","A pasta deve conter game_scarlett_master.exe e appdata0.rpf."}},
        {"Rollback stopped. The files are still in ",new[]{"Wiederherstellung gestoppt. Dateien in ","Restauración detenida. Archivos en ","Restauration interrompue. Fichiers dans ","Restauração interrompida. Arquivos em "}},
        {"Installation is complete. Select the Xbox folder in the launcher.",new[]{"Installation abgeschlossen. Wähle den Xbox-Ordner im Launcher.","Instalación completa. Elige la carpeta de Xbox en el lanzador.","Installation terminée. Choisissez le dossier Xbox dans le lanceur.","Instalação concluída. Escolha a pasta do Xbox no iniciador."}},
        {"ZIP checksum mismatch. Choose the package for this version or download it again.",new[]{"Falsche ZIP-Prüfsumme. Wähle die passende ZIP oder lade sie erneut herunter.","La suma del ZIP no coincide. Selecciona el ZIP correcto o descárgalo otra vez.","Empreinte du ZIP incorrecte. Choisissez la bonne archive ou téléchargez-la à nouveau.","SHA-256 incorreto. Escolha o ZIP correspondente ou baixe-o de novo."}},
        {"Close this installation of Project IV and retry the update.",new[]{"Schließe Project IV und versuche es erneut.","Cierra Project IV y vuelve a intentar la actualización.","Fermez Project IV et réessayez la mise à jour.","Feche o Project IV e tente atualizar novamente."}},
    };
    public static string Translate(bool english,string ru,string en) {
        if(!english)return ru;
        string[] values;
        return Selected>=2 && Lines.TryGetValue(en,out values)?values[Selected-2]:en;
    }
}