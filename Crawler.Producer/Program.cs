using System.Text;
using HtmlAgilityPack;
using Fizzler.Systems.HtmlAgilityPack;
using RabbitMQ.Client;

Console.WriteLine("=== BẮT ĐẦU CRAWLER PRODUCER ===");

const string QueueName = "crawler";
const string SourceUrl = "https://vnexpress.net/the-thao";


var web = new HtmlWeb();
var doc = web.Load(SourceUrl); 
var listLinkNode = doc.DocumentNode.QuerySelectorAll("article h3.title-news a");

List<string> links = new List<string>();
if (listLinkNode != null)
{
    foreach (var linkNode in listLinkNode)
    {
        var href = linkNode.GetAttributeValue("href", "");
        if (!string.IsNullOrEmpty(href) && !href.Contains("video")) 
        {
            links.Add(href);
        }
    }
}

Console.WriteLine($"[INFO] Đã quét được {links.Count} link bài viết.");

var factory = new ConnectionFactory { HostName = "localhost" };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);

foreach (var link in links)
{
    var body = Encoding.UTF8.GetBytes(link);
    var properties = channel.CreateBasicProperties();
    properties.Persistent = true;

    channel.BasicPublish(exchange: string.Empty, routingKey: QueueName, basicProperties: properties, body: body);
    Console.WriteLine($"[x] Đã gửi link thành công: {link}");
}

Console.WriteLine("Hoàn thành! Nhấn phím bất kỳ để thoát.");
Console.ReadLine();