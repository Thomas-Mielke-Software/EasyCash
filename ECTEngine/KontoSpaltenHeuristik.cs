// KontoSpaltenHeuristik.cs -- Breite der optionalen Konto-Spalte im
// Journal nach Datum (ECTViews.Journal.JournalViewModel).
//
// Reine Arithmetik ueber vorab gemessene Textbreiten, darum hier in der
// Engine: so laesst sie sich ohne WPF testen. Das Messen (FormattedText)
// bleibt im ViewModel.
//
// Diese Datei ist Bestandteil von EasyCash&Tax, der freien EÜR-Fibu
// Copyleft (GPLv3) 2026 Thomas Mielke

using System;
using System.Collections.Generic;
using System.Linq;

namespace ECTEngine
{
    /// <summary>
    /// Entscheidet, wie breit die Konto-Spalte wird. Die Spalte teilt sich den
    /// Platz mit der Beschreibung (sie sitzt rechts in deren Zelle); alles,
    /// was sie bekommt, fehlt der Beschreibung.
    ///
    /// Modus "automatisch": Die Spalte erscheint nur, wenn auch MIT ihr
    /// höchstens <see cref="ToleranzAnteil"/> aller Beschreibungen umbrechen
    /// müssen. Reicht der Platz für die volle Breite nicht, wird die Spalte
    /// schmaler (Kontonamen dann mit "..." gekürzt, voller Name im Tooltip),
    /// aber nie schmaler als die Mindestbreite -- darunter keine Spalte.
    ///
    /// MONOTON in der Breite: Die Regel vergleicht mit einer festen
    /// Bezugsbreite (der Beschreibung an der Toleranzgrenze, über ALLE
    /// Buchungen), deshalb wächst die Spaltenbreite mit dem Platz nur und
    /// schaltet beim Größenändern an genau einem Punkt um
    /// (<see cref="Umschaltpunkt"/>). Die erste Fassung zählte nur
    /// "zusätzliche" Umbrüche, also Beschreibungen, die beim AKTUELLEN Platz
    /// noch einzeilig waren. Beim Breiterziehen rutschte so eine lange
    /// Beschreibung in diese Menge, und die Spalte verschwand wieder -- sie
    /// flackerte beim Ziehen am Fensterrand.
    /// </summary>
    public static class KontoSpaltenHeuristik
    {
        /// <summary>Anteil der Beschreibungen, die bei eingeblendeter Spalte
        /// umbrechen dürfen (5 %).</summary>
        public const double ToleranzAnteil = 0.05;

        /// <summary>Höchstens dieser Anteil des Beschreibungsplatzes geht an
        /// die Konto-Spalte -- auch im Modus "immer".</summary>
        public const double MaxAnteil = 0.4;

        /// <param name="modus">true = immer, false = nie, null = automatisch.</param>
        /// <param name="platz">Breite, die Beschreibung UND Konto zusammen
        /// haben (Inhaltsbreite der Zelle).</param>
        /// <param name="kontoBedarf">Breite, die der längste Kontoname bzw.
        /// der Spaltenkopf samt Rand braucht.</param>
        /// <param name="kontoMin">Kleinste sinnvolle Spaltenbreite.</param>
        /// <param name="beschreibungsBreiten">Gemessene Breite jeder
        /// angezeigten Beschreibung (ohne Umbruch).</param>
        /// <returns>Spaltenbreite; 0 = Spalte ausblenden.</returns>
        public static double Breite(bool? modus, double platz, double kontoBedarf,
            double kontoMin, IEnumerable<double> beschreibungsBreiten)
        {
            if (modus == false || kontoBedarf <= 0) return 0.0;

            kontoMin = Math.Min(kontoMin, kontoBedarf);
            double voll = Math.Min(kontoBedarf, Math.Max(0.0, platz) * MaxAnteil);

            if (modus == true)
                return Math.Max(kontoMin, voll);

            // Beide Grenzen wachsen mit dem Platz (voll und platz - bezug),
            // also auch ihr Minimum: genau ein Umschaltpunkt.
            double breite = Math.Min(voll, platz - Bezugsbreite(beschreibungsBreiten));
            return breite >= kontoMin ? breite : 0.0;
        }

        /// <summary>
        /// Breite der Beschreibung an der Toleranzgrenze: die
        /// (n x <see cref="ToleranzAnteil"/> + 1)-längste aller Beschreibungen.
        /// Passt sie neben die Spalte, brechen höchstens 5 % um. 0 ohne
        /// Beschreibungen.
        /// </summary>
        public static double Bezugsbreite(IEnumerable<double> beschreibungsBreiten)
        {
            var absteigend = (beschreibungsBreiten ?? Enumerable.Empty<double>())
                .OrderByDescending(d => d).ToList();
            if (absteigend.Count == 0) return 0.0;
            int toleranz = (int)Math.Floor(absteigend.Count * ToleranzAnteil);
            return absteigend[Math.Min(toleranz, absteigend.Count - 1)];
        }

        /// <summary>
        /// Kleinster Platz, ab dem die Spalte im Modus "automatisch" erscheint;
        /// darunter ist sie aus, darüber an (und wächst bis zum Bedarf).
        /// Unendlich, wenn es keine Kontonamen gibt.
        /// </summary>
        public static double Umschaltpunkt(double kontoBedarf, double kontoMin,
            IEnumerable<double> beschreibungsBreiten)
        {
            if (kontoBedarf <= 0) return double.PositiveInfinity;
            kontoMin = Math.Min(kontoMin, kontoBedarf);
            // voll >= kontoMin  <=>  platz >= kontoMin / MaxAnteil
            // platz - bezug >= kontoMin  <=>  platz >= bezug + kontoMin
            return Math.Max(kontoMin / MaxAnteil,
                            Bezugsbreite(beschreibungsBreiten) + kontoMin);
        }
    }
}
