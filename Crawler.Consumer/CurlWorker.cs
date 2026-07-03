using System.Text;
using Fizzler.Systems.HtmlAgilityPack;
using HtmlAgilityPack;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Crawler.Shared.Data;
using Crawler.Shared.Models;

namespace Crawler.Consumer;

public class CurlWorker : BackgroundService
{
    private const string QueueName = "crawler";
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<CurlWorker> _logger;


    public CurlWorker(IServiceScopeFactory scopeFactory, ILogger<CurlWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    private void ReceiveLink()
    {

        var factory = new ConnectionFactory() { HostName = "localhost" };
        var connection = factory.CreateConnection();
        var channel = connection.CreateModel();

        channel.QueueDeclare(queue: QueueName, durable: true, exclusive: false, autoDelete: false, arguments: null);
        channel.BasicQos(prefetchSize: 0, prefetchCount: 1, global: false);

        var consumer = new EventingBasicConsumer(channel);

        consumer.Received += (model, ea) =>
        {
            var body = ea.Body.ToArray();
            var link = Encoding.UTF8.GetString(body);

            Console.WriteLine($"\n[v] Nhận được link: {link}");

            try
            {
                ProcessLink(link);
            }
            catch (Exception e)
            {
                _logger.LogError("Lỗi xử lý Link: " + e.Message);
            }


            channel.BasicAck(deliveryTag: ea.DeliveryTag, multiple: false);
        };

        channel.BasicConsume(queue: QueueName, autoAck: false, consumer: consumer);

        Console.WriteLine(" [*] Đang chờ work từ Queue.");

    }

    private void ProcessLink(string link)
    {
        _logger.LogInformation("Đang tải dữ liệu từ url: " + link);


        using var scope = _scopeFactory.CreateScope();
        var _dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();


        if (_dbContext.Articles.Any(a => a.Url == link))
        {
            _logger.LogInformation("-> Bài viết đã có trong DB, bỏ qua.");
            return;
        }

        var web = new HtmlWeb();
        var doc = web.Load(link);
        var articleNode = doc.DocumentNode.QuerySelector("article");

        if (articleNode == null)
        {
            _logger.LogWarning("-> Không tìm thấy thẻ <article>, bỏ qua.");
            return;
        }


        var title = articleNode.QuerySelector("h1.title-detail")?.InnerText.Trim() ?? "Không có tiêu đề";
        var description = articleNode.QuerySelector("p.description")?.InnerText.Trim() ?? "";


        var normalH1 = articleNode.QuerySelector("h1.title-detail");
        normalH1?.Remove();


        var specialH1 = articleNode.QuerySelector("div.section-inner.inset-column.special-column h1");
        specialH1?.Remove();

        var content = articleNode.InnerHtml;

        var article = new Article()
        {
            Title = title,
            Description = description,
            Content = content,
            Url = link,
            CrawledAt = DateTime.Now
        };

        _dbContext.Articles.Add(article);
        _dbContext.SaveChanges();
        _logger.LogInformation("-> [OK] Đã lưu thành công: " + title);
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        ReceiveLink();
        return Task.CompletedTask;
    }
}