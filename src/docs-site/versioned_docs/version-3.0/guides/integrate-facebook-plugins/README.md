---
last_update:
  date: 2020-05-10
page_authors:
  - "Zoltán Lehóczky"
  - "Antoine Griffard"
---

# Integrate Facebook Social Plugins

In order to integrate Social plugins from Facebook, you must enable and configure The `OrchardCore.Facebook.Widgets` module. You can learn more about [here](../../reference/modules/Facebook/README.md)

## What you will build

You will build a Blog and give the ability to your readers to share quotes using the [Quote Plugin](https://developers.facebook.com/docs/plugins/quote).

## What you will need

Follow the guide to [create a new Orchard Core CMS website](../../guides/create-cms-application/README.md)

## Login to admin and enable Facebook Social Plugins Widgets Feature

Navigate to <https://localhost:5001/admin> and enable the Facebook Social Plugins Widgets.

![The Features page filtered on "face", with the Facebook Social Plugins Widgets feature checked](assets/enable-facebook-widgets.jpg)

Create a new application at <https://developers.facebook.com/apps/> and copy the appid and app secret to <https://localhost:5001/Admin/Settings/OrchardCore.Facebook>

![The Facebook settings page, with the application identifier, the secret key and the JavaScript SDK options](assets/update-facebook-settings.jpg)

## Add the Facebook Quote widget to Footer Layer

Navigate to <https://localhost:5001/OrchardCore.Layers/Admin/Index>. At the Footer Zone Press Add Widget and Select `Facebook Quote` from the list.

![The Edit Widget Layers page, with Facebook Quote highlighted in the Add Widget menu](assets/add-fb-widget.jpg)

Give a title and publish the widget.

![The Edit Facebook Quote page, with a title and the Always layer selected](assets/configure-fb-widget.jpg)

## Check the result

Navigate to a blog post eg. <https://localhost:5001/blog/post-1> and select the title. Now you can share is as a Quote.

![A blog post with its title selected and a Share Quote button of Facebook above the selection](assets/share-post-1-title.jpg)

## Summary

You just integrated the "Facebook Quote" Social Plugin to your Blog!
