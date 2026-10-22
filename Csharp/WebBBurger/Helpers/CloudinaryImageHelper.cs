using System.Text.RegularExpressions;

namespace WebBBurger.Helpers;

/// <summary>
/// Transforme les URLs Cloudinary à la volée (c_fill, g_auto, q_auto, f_auto) et construit
/// des attributs srcset responsives. Les URLs non Cloudinary (jeu de démo, fichiers locaux)
/// sont renvoyées telles quelles, sans modification.
/// </summary>
public static class CloudinaryImageHelper
{
    private const string CloudinaryHost = "res.cloudinary.com";
    private const string UploadMarker = "/image/upload/";

    // Paramètres de transformation Cloudinary reconnus en début de segment.
    private static readonly Regex TransformSegmentPattern = new(
        @"^(?:c|w|h|x|y|r|g|e|b|o|q|f|dpr|ar|fl|if|co|bo|du|dn|dl|cs|p|so|z|ac|a|u|l|t|vc|fn|ki|pg|vs)_",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>Indique si l'URL pointe vers le CDN Cloudinary.</summary>
    public static bool IsCloudinary(string? url)
        => !string.IsNullOrWhiteSpace(url)
           && Uri.TryCreate(url, UriKind.Absolute, out var uri)
           && uri.Host.Equals(CloudinaryHost, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Insère (ou remplace) la transformation Cloudinary dans l'URL.
    /// Exemple : .../image/upload/v123/produit.jpg
    ///        → .../image/upload/c_fill,g_auto,w_800,h_800,q_auto,f_auto/v123/produit.jpg
    /// Retourne l'URL inchangée si elle n'est pas Cloudinary.
    /// </summary>
    public static string? Transform(string? url, int width, int height)
    {
        if (!IsCloudinary(url) || width <= 0 || height <= 0)
        {
            return url;
        }

        var marker = url!.IndexOf(UploadMarker, StringComparison.OrdinalIgnoreCase);
        if (marker < 0)
        {
            return url;
        }

        var head = url[..(marker + UploadMarker.Length)];
        var tail = url[(marker + UploadMarker.Length)..];

        // Une transformation est déjà présente : on la remplace par la nôtre.
        var slash = tail.IndexOf('/');
        if (slash > 0 && IsTransformSegment(tail[..slash]))
        {
            tail = tail[(slash + 1)..];
        }

        return $"{head}c_fill,g_auto,w_{width},h_{height},q_auto,f_auto/{tail}";
    }

    /// <summary>
    /// Construit un srcset Cloudinary à partir d'une liste de largeurs.
    /// <paramref name="aspectRatio"/> = largeur / hauteur (1.0 pour un carré).
    /// Retourne null si l'URL n'est pas Cloudinary (le navigateur utilisera alors src seul).
    /// </summary>
    public static string? BuildSrcSet(string? url, double aspectRatio, params int[] widths)
    {
        if (!IsCloudinary(url) || widths.Length == 0 || aspectRatio <= 0)
        {
            return null;
        }

        var candidates = new List<string>(widths.Length);
        foreach (var width in widths.Distinct().OrderBy(w => w))
        {
            if (width <= 0)
            {
                continue;
            }

            var height = Math.Max(1, (int)Math.Round(width / aspectRatio));
            candidates.Add($"{Transform(url, width, height)} {width}w");
        }

        return candidates.Count == 0 ? null : string.Join(", ", candidates);
    }

    private static bool IsTransformSegment(string segment)
    {
        // v123456/ n'est pas une transformation mais la version de l'asset.
        if (segment.StartsWith('v') && segment.Length > 1 && char.IsDigit(segment[1]))
        {
            return false;
        }

        return TransformSegmentPattern.IsMatch(segment);
    }
}
