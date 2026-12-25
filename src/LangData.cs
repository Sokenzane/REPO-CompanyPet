using System.Collections.Generic;

namespace CompanyPet
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue", ["1. General"] = "1. Général", ["General"] = "Général", ["Enabled"] = "Activé", ["Volume"] = "Volume",
            ["WhistleKey"] = "Touche du sifflet", ["PetName"] = "Nom du chien",
            ["2. Shop"] = "2. Magasin", ["AdoptPriceK"] = "Prix du chien (K)", ["RepairPriceK"] = "Prix de la réparation (K)",
            ["KibbleBagsMin"] = "Sacs de croquettes min", ["KibbleBagsMax"] = "Sacs de croquettes max",
            ["KibblePriceMinK"] = "Prix min des croquettes (K)", ["KibblePriceMaxK"] = "Prix max des croquettes (K)",
            ["3. Hunger"] = "3. Faim", ["PerLevel"] = "Par niveau", ["PerObject"] = "Par objet", ["PerBag"] = "Par sac", ["StarveForGood"] = "Perte définitive",
            ["7. Growth"] = "7. Croissance", ["Ages"] = "Âges", ["WellFed"] = "Bien nourri (%)", ["LevelsToYoung"] = "Niveaux avant jeune", ["LevelsToAdult"] = "Niveaux avant adulte",
            ["CastleBite"] = "Morsure du château (%)", ["BabyRange"] = "Rayon du bébé", ["AdultBites"] = "L'adulte mord", ["BiteStun"] = "Durée d'étourdissement (s)", ["BiteEvery"] = "Délai entre deux morsures (s)",
            ["4. Work"] = "4. Travail", ["Range"] = "Rayon d'action", ["MaxWeight"] = "Poids max", ["DigPerLevel"] = "Objets déterrés par niveau",
            ["BitesPerLevel"] = "Morsures par niveau", ["BiteDamage"] = "Dégâts des morsures (%)",
            ["5. Danger"] = "5. Danger", ["Fear"] = "Peur", ["YelpAttracts"] = "Le cri attire", ["Health"] = "Santé", ["FriendlyFire"] = "Tir ami",
            ["6. Dev"] = "6. Dev", ["DevMenuEnabled"] = "Menu de test activé", ["DevMenuKey"] = "Touche du menu de test"
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Active le chien. Chaque joueur a besoin du mod ; les réglages de l'hôte comptent. Prend effet après un redémarrage du jeu.",
            ["1. General|Volume"] = "Volume des sons du chien sur cet ordinateur.",
            ["1. General|WhistleKey"] = "Sifflet. Le chien te suit au début de chaque niveau. Chaque coup donne l'ordre suivant : travailler, rentrer au vaisseau, me suivre.",
            ["1. General|PetName"] = "Nom du prochain chien adopté quand tu es l'hôte. Vide : un nom au hasard.",
            ["2. Shop|AdoptPriceK"] = "Prix d'un nouveau chien, en milliers.",
            ["2. Shop|RepairPriceK"] = "Prix d'une réparation quand l'équipe a rapporté la puce mémoire, en milliers.",
            ["2. Shop|KibbleBagsMin"] = "Nombre minimum de sacs de croquettes dans un magasin. Un de plus pour un chien adulte.",
            ["2. Shop|KibbleBagsMax"] = "Nombre maximum de sacs de croquettes dans un magasin. Un de plus pour un chien adulte.",
            ["2. Shop|KibblePriceMinK"] = "Prix le plus bas d'un sac, en milliers. Prend effet après un redémarrage du jeu.",
            ["2. Shop|KibblePriceMaxK"] = "Prix le plus haut d'un sac, en milliers. Prend effet après un redémarrage du jeu.",
            ["3. Hunger|PerLevel"] = "Nourriture brûlée par un jeune chien au début de chaque niveau (sa barre contient 100). Un bébé brûle un tiers de moins sur 60, un adulte deux tiers de plus sur 150.",
            ["3. Hunger|PerObject"] = "Nourriture brûlée par un jeune chien pour chaque objet rapporté. Un bébé brûle moins, un adulte un peu plus.",
            ["3. Hunger|PerBag"] = "Nourriture contenue dans un sac de croquettes.",
            ["3. Hunger|StarveForGood"] = "Un chien qui finit un niveau le ventre vide s'éteint. Activé : après deux niveaux comme ça, il est perdu et il en faut un nouveau. Désactivé : il attend qu'on le nourrisse ou qu'on le répare.",
            ["4. Work|Range"] = "Jusqu'où un jeune chien va chercher un objet, en mètres. Un adulte va un tiers plus loin.",
            ["4. Work|BabyRange"] = "Distance autour de son joueur où un bébé cherche des objets, en mètres.",
            ["4. Work|MaxWeight"] = "Objet le plus lourd qu'un bébé ou un jeune chien peut porter, dans l'unité de masse du jeu. Un adulte porte deux fois et demie plus.",
            ["4. Work|DigPerLevel"] = "Nombre d'objets qu'un chien heureux peut déterrer dans un niveau.",
            ["4. Work|BitesPerLevel"] = "Nombre d'objets qu'un chien affamé peut mordre dans un niveau. Il ne mord jamais si l'objectif devenait impossible.",
            ["4. Work|BiteDamage"] = "Part de la valeur d'un objet perdue à chaque morsure, en pourcentage.",
            ["4. Work|CastleBite"] = "Seulement avec le mod Bouncy Castle. Probabilité, en pourcentage, qu'un chien qui a faim s'attaque à un château posé près de lui, tirée toutes les une à deux minutes. Le double quand il est affamé. Un seul trou par niveau. 0 : jamais.",
            ["5. Danger|Fear"] = "Le chien réagit aux monstres : un bébé se cache derrière son joueur, un jeune grogne puis court au vaisseau, un adulte peut mordre.",
            ["5. Danger|AdultBites"] = "Un chien adulte en forme mord un monstre une fois pour l'étourdir, puis recule. Jamais les plus gros.",
            ["5. Danger|BiteStun"] = "Durée pendant laquelle un monstre mordu reste étourdi, en secondes.",
            ["5. Danger|BiteEvery"] = "Secondes avant que le chien ose mordre un monstre à nouveau.",
            ["7. Growth|Ages"] = "Un nouveau chien est un bébé. Bien nourri assez longtemps, il peut grandir : une caisse attend alors dans le vaisseau et n'importe quel joueur peut l'utiliser. Désactivé : tous les chiens restent celui de la version 1.0.",
            ["7. Growth|WellFed"] = "Un niveau compte quand le chien le finit avec au moins cette part de sa barre de faim, en pourcentage.",
            ["7. Growth|LevelsToYoung"] = "Niveaux qui comptent avant qu'un bébé puisse devenir un jeune chien.",
            ["7. Growth|LevelsToAdult"] = "Niveaux qui comptent avant qu'un jeune chien puisse devenir adulte.",
            ["5. Danger|YelpAttracts"] = "Les monstres proches peuvent entendre le chien apeuré.",
            ["5. Danger|Health"] = "Santé d'un jeune chien. Un bébé en a les deux tiers, un adulte le double. Il se répare lentement tout seul.",
            ["5. Danger|FriendlyFire"] = "Les armes des joueurs peuvent blesser le chien.",
            ["6. Dev|DevMenuEnabled"] = "Menu de test de l'hôte.",
            ["6. Dev|DevMenuKey"] = "Ouvre le menu de test (aussi accessible depuis le Sokenzane Dev Hub, F9)."
        };
    }
}
