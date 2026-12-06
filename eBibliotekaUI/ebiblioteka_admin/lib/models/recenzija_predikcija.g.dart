// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'recenzija_predikcija.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

RecenzijaPredikcija _$RecenzijaPredikcijaFromJson(Map<String, dynamic> json) =>
    RecenzijaPredikcija(
      recenzijaId: (json['recenzijaId'] as num?)?.toInt(),
      preporucenoOdobrenje: json['preporucenoOdobrenje'] as bool? ?? false,
      vjerovatnocaOdobrenja:
          (json['vjerovatnocaOdobrenja'] as num?)?.toDouble() ?? 0.0,
      score: (json['score'] as num?)?.toDouble() ?? 0.0,
    );

Map<String, dynamic> _$RecenzijaPredikcijaToJson(
        RecenzijaPredikcija instance) =>
    <String, dynamic>{
      'recenzijaId': instance.recenzijaId,
      'preporucenoOdobrenje': instance.preporucenoOdobrenje,
      'vjerovatnocaOdobrenja': instance.vjerovatnocaOdobrenja,
      'score': instance.score,
    };
