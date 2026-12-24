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
            ["4. Work"] = "4. Travail", ["Range"] = "Rayon d'action", ["MaxWeight"] = "Poids max", ["DigPerLevel"] = "Objets déterrés par niveau",
            ["BitesPerLevel"] = "Morsures par niveau", ["BiteDamage"] = "Dégâts des morsures (%)",
            ["5. Danger"] = "5. Danger", ["Fear"] = "Peur", ["YelpAttracts"] = "Le cri attire", ["Health"] = "Santé", ["FriendlyFire"] = "Tir ami",
            ["6. Dev"] = "6. Dev", ["DevMenuEnabled"] = "Menu de test activé", ["DevMenuKey"] = "Touche du menu de test"
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Active le chien. Chaque joueur a besoin du mod ; les réglages de l'hôte comptent. Prend effet après un redémarrage du jeu.",
            ["1. General|Volume"] = "Volume des sons du chien sur cet ordinateur.",
            ["1. General|WhistleKey"] = "Sifflet : le chien rentre au camion et attend. Siffle encore pour le renvoyer au travail.",
            ["1. General|PetName"] = "Nom du prochain chien adopté quand tu es l'hôte. Vide : un nom au hasard.",
            ["2. Shop|AdoptPriceK"] = "Prix d'un nouveau chien, en milliers.",
            ["2. Shop|RepairPriceK"] = "Prix d'une réparation quand l'équipe a rapporté la puce mémoire, en milliers.",
            ["2. Shop|KibbleBagsMin"] = "Nombre minimum de sacs de croquettes dans un magasin.",
            ["2. Shop|KibbleBagsMax"] = "Nombre maximum de sacs de croquettes dans un magasin.",
            ["2. Shop|KibblePriceMinK"] = "Prix le plus bas d'un sac, en milliers. Prend effet après un redémarrage du jeu.",
            ["2. Shop|KibblePriceMaxK"] = "Prix le plus haut d'un sac, en milliers. Prend effet après un redémarrage du jeu.",
            ["3. Hunger|PerLevel"] = "Nourriture brûlée au début de chaque niveau (100 = estomac plein).",
            ["3. Hunger|PerObject"] = "Nourriture brûlée pour chaque objet rapporté.",
            ["3. Hunger|PerBag"] = "Nourriture contenue dans un sac de croquettes.",
            ["3. Hunger|StarveForGood"] = "Un chien qui finit un niveau le ventre vide s'éteint. Activé : après deux niveaux comme ça, il est perdu et il en faut un nouveau. Désactivé : il attend qu'on le nourrisse ou qu'on le répare.",
            ["4. Work|Range"] = "Jusqu'où le chien va chercher un objet, en mètres.",
            ["4. Work|MaxWeight"] = "Objet le plus lourd que le chien peut porter, dans l'unité de masse du jeu.",
            ["4. Work|DigPerLevel"] = "Nombre d'objets qu'un chien heureux peut déterrer dans un niveau.",
            ["4. Work|BitesPerLevel"] = "Nombre d'objets qu'un chien affamé peut mordre dans un niveau. Il ne mord jamais si l'objectif devenait impossible.",
            ["4. Work|BiteDamage"] = "Part de la valeur d'un objet perdue à chaque morsure, en pourcentage.",
            ["5. Danger|Fear"] = "Le chien lâche tout et court au camion quand il voit un monstre.",
            ["5. Danger|YelpAttracts"] = "Les monstres proches peuvent entendre le chien apeuré.",
            ["5. Danger|Health"] = "Santé du chien. Il se répare lentement tout seul.",
            ["5. Danger|FriendlyFire"] = "Les armes des joueurs peuvent blesser le chien.",
            ["6. Dev|DevMenuEnabled"] = "Menu de test de l'hôte.",
            ["6. Dev|DevMenuKey"] = "Ouvre le menu de test (aussi accessible depuis le Sokenzane Dev Hub, F9)."
        };
    }
}
