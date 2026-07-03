using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Crawler.Shared.Models;

public class Article
{
    [Key]
    public int Id { get; set; }

    [Required, StringLength(500)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "text")]
    public string? Description { get; set; }

    [Column(TypeName = "longtext")]
    public string? Content { get; set; }

    [Required]
    public string Url { get; set; } = string.Empty;

    public DateTime CrawledAt { get; set; } = DateTime.Now;
}